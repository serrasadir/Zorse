"""Game Center rozetlerini App Store Connect API ile yükler (rozet + EN/TR metin + görsel).
Listede olmayan rozet silinir (sadece yayına girmemişse olur; önce silme: puan sınırını açar).
Var olan rozetin puanı / gizliliği / metni listeden farklıysa güncellenir (önce bütün güncellemeler: puan düşüşü
1000 sınırını yeni rozetlerden önce açar), eksik dil ya da görsel tamamlanır: tekrar çalıştırmak güvenli.
Id'ler Assets/_Project/Scripts/Systems/Social/Achievements.cs, liste OYUN.md §10.1, görseller zorse-blender build_badges.py.

Anahtar repoya girmez; ortam değişkenleri:
  ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_PATH (.p8)
Kullanım (PyJWT + cryptography gerekir):
  python3 tools/asc_achievements.py --check     # sadece okur
  python3 tools/asc_achievements.py --upload
"""
import json
import os
import sys
import time
import urllib.error
import urllib.request

import jwt

BUNDLE_ID = "com.zorsestudio.leftnocrumbs"
BADGE_DIR = os.path.expanduser("~/Developer/zorse-blender/badges")
API = "https://api.appstoreconnect.apple.com/v1"

# id, puan, gizli, (TR ad, koşul, kazanınca), (EN ad, koşul, kazanınca)
ACHIEVEMENTS = [
    ("lnc_first_run", 10, False, ("Afiyet Olsun", "İlk run'ını bitir.", "İlk lokma hep en tatlısıdır."),
     ("Bon Appétit", "Finish your first run.", "The first bite is always the sweetest.")),
    ("lnc_quick_death", 10, True, ("Aperatif", "İlk dakikada öl.", "Meze sendin."),
     ("Appetizer", "Get caught in the first minute.", "Turns out you were the snack.")),
    ("lnc_reach_dev", 20, False, ("Şehir Bana Dar", "Dev boyuna ulaş.", "Şehir artık senin tabağın."),
     ("Too Big to Fail", "Reach Colossal size.", "The city is your plate now.")),
    ("lnc_first_win", 30, False, ("Kırıntı Bırakmadın", "Herhangi bir haritada kazan.", "Tabak tertemiz."),
     ("Left No Crumbs", "Win a run on any map.", "Plate licked clean.")),
    ("lnc_no_damage", 30, False, ("Kılı Bile Kıpırdamadı", "10 dakika boyunca hiç hasar alma.", "Kılın yok ama olsa kıpırdamazdı."),
     ("Not a Scratch", "Take no damage for 10 minutes straight.", "No hair, but not a single one out of place.")),
    ("lnc_tank", 25, False, ("Tank Tatlısı", "Şehirde Polis Tankı'nı alt et.", "Paletli tatlı, bol şerbetli."),
     ("Tank You Very Much", "Defeat the Police Tank in the city.", "Treads included, no refunds.")),
    ("lnc_helicopter", 30, False, ("Pervaneli Dürüm", "Şehirde Polis Helikopteri'ni yut.", "Pervanesi biraz dişe geldi."),
     ("Rotor Rolls", "Swallow the Police Helicopter in the city.", "A little crunchy around the blades.")),
    ("lnc_police_feast", 30, False, ("Karakol Kahvaltısı", "Bir run'da 100 polis (ya da muhafız) yut.", "Serpme kahvaltı, üniformalı."),
     ("Breakfast at the Precinct", "Swallow 100 police (or guards) in one run.", "Full breakfast, uniforms included.")),
    ("lnc_riot_police", 20, False, ("Kalkan mı? Çatal Bıçak!", "Şehirde çevik kuvvet polisini yut.", "Kalkanı tabak niyetine kullandın."),
     ("Shield Snack", "Swallow a riot officer in the city.", "Used the shield as a plate.")),
    ("lnc_motor_police", 20, False, ("Kask Zorunluymuş", "Şehirde motorlu polisi yut.", "Kaskı da yedin, güvenlik önemli."),
     ("Helmet Optional", "Swallow a motorcycle cop in the city.", "Ate the helmet too. Safety first.")),
    ("lnc_robot_dog", 10, False, ("Mama Saati", "Şehirde robot köpek yut.", "Hav! (Metalik bir hav.)"),
     ("Good Boy, Good Bite", "Swallow a robot dog in the city.", "Woof. (A metallic woof.)")),
    ("lnc_black_hole", 30, False, ("Midede Olay Ufku", "Kara Delik evrimini aç.", "Işık bile kaçamıyor, tatlı hiç kaçamaz."),
     ("Event Horizon Buffet", "Unlock the Black Hole evolution.", "Not even light escapes. Dessert never stood a chance.")),
    ("lnc_gas_kills", 30, True, ("Kimse Görmedi", "Sindirim Gazı'yla toplam 50 düşman devir.", "Kimse görmedi ama herkes anladı."),
     ("Silent but Deadly", "Take down 50 enemies with Digestive Gas.", "Nobody saw it. Everybody smelled it.")),
    ("lnc_slip_dogs", 30, False, ("Dikkat Islak Zemin", "Şehirde Kaygan Zemin'le toplam 20 robot köpek kaydır.", "Uyarı tabelası vardı, okumadılar."),
     ("Caution: Wet Floor", "Make 20 robot dogs slip on Slippery Floor in the city.", "There was a sign. They didn't read it.")),
    ("lnc_split", 20, False, ("Ben, Ben ve Yine Ben", "Bölünme kartını al.", "Kalabalık, ama hepsi sen."),
     ("Me, Myself & Me", "Pick the Split card.", "A crowd, and it's all you.")),
    ("lnc_fully_loaded", 30, False, ("Full Paket", "3 aktif ve 3 pasif skill'in hepsini max seviyeye çıkar.", "Menüde ne varsa."),
     ("Fully Loaded", "Max out all 3 active and 3 passive skills.", "Everything on the menu.")),
    ("lnc_ferris_wheel", 20, True, ("Çark-ı Felek", "Dönme dolaba ya da yel değirmenine dönüş.", "Lunapark bugün kapalı."),
     ("Spin Cycle", "Become the Ferris wheel or the windmill.", "The fair is closed today.")),
    ("lnc_win_topik", 25, False, ("Rüzgar Gibi Geçti", "Topik ile kazan.", "Arkasında toz bile kalmadı."),
     ("Gone with the Wind", "Win with Topik.", "Not even dust left behind.")),
    ("lnc_win_miknato", 25, False, ("Çekim Merkezi", "Mıknato ile kazan.", "Her şey kendiliğinden geldi."),
     ("Personal Magnetism", "Win with Mıknato.", "Everything just came running.")),
    ("lnc_win_fisek", 25, False, ("Kutlamaya Değer", "Fişek ile kazan.", "Havai fişekler senin için."),
     ("Something to Celebrate", "Win with Fişek.", "The fireworks are for you.")),
    ("lnc_win_dalcik", 25, False, ("Dayak Cennetten Çıkma", "Dalcık ile kazan.", "Sopa her zaman haklıdır."),
     ("Stick to the Plan", "Win with Dalcık.", "The stick always wins.")),
    ("lnc_win_cano", 25, False, ("Sıfır Atık", "Cano ile kazan.", "Geri dönüşüm kazandırır."),
     ("Zero Waste", "Win with Cano.", "Recycling pays off.")),
    ("lnc_all_characters", 30, False, ("Aile Sofrası", "Tüm karakterleri aç.", "Sofra kuruldu, herkes burada."),
     ("Family Dinner", "Unlock every character.", "Table's set, everyone's here.")),
    ("lnc_win_all", 40, False, ("Beşi Bir Yerde", "Beş karakterle de kazan.", "Çorbadan tatlıya tam menü."),
     ("Full Course Menu", "Win with all five characters.", "Starter to dessert, the full menu.")),
    ("lnc_pedestrians", 20, False, ("Nüfus Sayımı Bozuldu", "Toplam 1.000 yaya yut.", "Belediye rakamları tutturamıyor."),
     ("Census Problem", "Swallow 1,000 pedestrians in total.", "City hall can't make the numbers add up.")),
    ("lnc_cars", 20, False, ("Trafik Rahatladı", "Toplam 500 araç yut.", "Şehirde ilk kez trafik yok."),
     ("Traffic Cleared", "Swallow 500 vehicles in total.", "First time this city has had no traffic.")),
    ("lnc_coins", 30, False, ("Kumbara Patladı", "Run'larda toplam 100.000 coin topla.", "Kumbara artık sensin."),
     ("Piggy Bank Burst", "Collect 100,000 coins across runs.", "You are the piggy bank now.")),
    ("lnc_pedestrians_2", 25, False, ("Kentsel Dönüşüm", "Toplam 5.000 yaya yut.", "Mahalle boşaldı, müteahhitler sevinçli."),
     ("Urban Renewal", "Swallow 5,000 pedestrians in total.", "The neighborhood's empty. Developers are thrilled.")),
    ("lnc_cars_2", 25, False, ("Trafik Tarihe Karıştı", "Toplam 2.500 araç yut.", "Trafik artık müzede."),
     ("Traffic Is History", "Swallow 2,500 vehicles in total.", "Traffic now lives in a museum.")),
    ("lnc_coins_2", 30, False, ("Kumbara Fabrikası", "Run'larda toplam 500.000 coin topla.", "Artık kumbara değil, darphane."),
     ("Piggy Bank Factory", "Collect 500,000 coins across runs.", "Not a piggy bank anymore. A mint.")),
    ("lnc_dragon", 30, False, ("Ejderha Kebabı", "Krallıkta ejderhayı yut.", "Kendi ateşinde pişti."),
     ("Dragon Kebab", "Swallow the dragon in the Kingdom.", "Cooked on its own fire.")),
    ("lnc_castle_wall", 20, False, ("Kale Kapısı Açık", "Krallıkta kale surundan bir lokma al.", "Kuşatmaya gerek yok, ısırmak yeter."),
     ("Gatecrasher", "Take a bite out of the castle walls in the Kingdom.", "Who needs a siege when you have teeth?")),
    ("lnc_carts", 20, False, ("Saman Alerjisi", "Krallıkta toplam 50 at arabası yut.", "Hapşu! Atlar da gitti."),
     ("Hay Fever", "Swallow 50 horse carts in the Kingdom.", "Achoo! There go the horses.")),
    ("lnc_gunship", 30, False, ("Gelecek Lezzetli", "Gelecekte savaş dronunu yut.", "Geleceğin tadı biraz metalik."),
     ("Future Tastes Good", "Swallow the war drone in the Future.", "The future tastes a bit metallic.")),
    ("lnc_checkpoint", 20, False, ("Kontrol Ettik, Yedik", "Gelecekte kontrol noktası kapısını yut.", "Kimlik sormadı, sormaz da."),
     ("Checkpoint Cleared", "Swallow a checkpoint gate in the Future.", "No ID check. Never again.")),
    ("lnc_hover_cars", 20, False, ("Uçan Atıştırmalık", "Gelecekte toplam 200 hover araç yut.", "Yerden yüksek, midede alçak."),
     ("Hover Snack", "Swallow 200 hover vehicles in the Future.", "High off the ground, low in your stomach.")),
    ("lnc_world_tour", 50, False, ("Dünya Turu", "Üç haritayı da kazan.", "Şehir, krallık, gelecek: hepsi afiyetle."),
     ("World Tour", "Win on all three maps.", "City, kingdom, future: all devoured.")),
    ("lnc_statue", 10, True, ("Heykel Kesildin", "Bir dakika boyunca kıpırdama.", "Güvercinler üstüne konmaya başladı."),
     ("Statue Mode", "Don't move for a full minute.", "The pigeons have started landing on you.")),
    ("lnc_combo", 10, True, ("Toplu Taşıma", "Bir saniyede 10 düşman devir.", "Hepsi aynı otobüse binmişti."),
     ("Rush Hour", "Take down 10 enemies within one second.", "They all caught the same bus.")),
    ("lnc_last_bite", 10, True, ("Son Lokma", "Canın %10'un altındayken kazan.", "Kalbin hâlâ ağzında, ama tabak boş."),
     ("Last Bite", "Win with less than 10% health left.", "Heart in your mouth, but the plate is empty.")),
    ("lnc_no_pedestrians", 40, False, ("Yaya Dostu", "Tek yaya yemeden kazan.", "Yayalara yol verdin, belediye teşekkür ediyor."),
     ("Pedestrian Friendly", "Win without swallowing a single pedestrian.", "You yielded to pedestrians. City hall thanks you.")),
]
LOCALES = (("tr", 3), ("en-US", 4))  # dil kodu, ACHIEVEMENTS satırındaki sütun

_token = (None, 0.0)


def token():
    global _token
    if _token[0] and time.time() < _token[1] - 60:
        return _token[0]
    key = open(os.environ["ASC_KEY_PATH"]).read()
    exp = time.time() + 15 * 60
    t = jwt.encode({"iss": os.environ["ASC_ISSUER_ID"], "iat": int(time.time()), "exp": int(exp), "aud": "appstoreconnect-v1"},
                   key, algorithm="ES256", headers={"kid": os.environ["ASC_KEY_ID"], "typ": "JWT"})
    _token = (t, exp)
    return t


def call(method, path, body=None):
    url = path if path.startswith("http") else API + path
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(url, data=data, method=method,
                                 headers={"Authorization": f"Bearer {token()}", "Content-Type": "application/json"})
    for attempt in range(4):  # ağ hatasında sadece GET tekrar denenir (POST tekrarı çift kayıt açabilir)
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                raw = r.read()
                return json.loads(raw) if raw else {}
        except urllib.error.HTTPError as e:
            sys.exit(f"{method} {path} → {e.code}\n{e.read().decode()[:2000]}")
        except OSError:
            if method != "GET" or attempt == 3:
                raise
            time.sleep(2 * (attempt + 1))


def get_all(path):
    out, url = [], path
    while url:
        page = call("GET", url)
        out += page.get("data", [])
        url = page.get("links", {}).get("next")
    return out


def rel(kind, rid):
    return {"data": {"type": kind, "id": rid}}


def upload_image(loc_id, png):
    size = os.path.getsize(png)
    img = call("POST", "/gameCenterAchievementImages", {"data": {
        "type": "gameCenterAchievementImages",
        "attributes": {"fileName": os.path.basename(png), "fileSize": size},
        "relationships": {"gameCenterAchievementLocalization": rel("gameCenterAchievementLocalizations", loc_id)}}})["data"]
    blob = open(png, "rb").read()
    for op in img["attributes"]["uploadOperations"]:
        chunk = blob[op["offset"]:op["offset"] + op["length"]]
        headers = {h["name"]: h["value"] for h in op.get("requestHeaders", [])}
        req = urllib.request.Request(op["url"], data=chunk, method=op["method"], headers=headers)
        urllib.request.urlopen(req).read()
    call("PATCH", f"/gameCenterAchievementImages/{img['id']}", {"data": {
        "type": "gameCenterAchievementImages", "id": img["id"], "attributes": {"uploaded": True}}})


def main():
    upload = "--upload" in sys.argv
    apps = call("GET", f"/apps?filter[bundleId]={BUNDLE_ID}")["data"]
    if not apps:
        sys.exit("Uygulama bulunamadı")
    app_id = apps[0]["id"]
    detail = call("GET", f"/apps/{app_id}/gameCenterDetail").get("data")
    if not detail:
        sys.exit("Game Center açık değil (gameCenterDetail yok)")
    detail_id = detail["id"]

    boards = get_all(f"/gameCenterDetails/{detail_id}/gameCenterLeaderboards?limit=200")
    print("Sıralamalar:", [b["attributes"]["vendorIdentifier"] for b in boards])
    existing = {a["attributes"]["vendorIdentifier"]: a for a in
                get_all(f"/gameCenterDetails/{detail_id}/gameCenterAchievements?limit=200")}
    print(f"Mevcut rozet: {len(existing)} · listede: {len(ACHIEVEMENTS)} · toplam puan: {sum(a[1] for a in ACHIEVEMENTS)}")

    if sum(a[1] for a in ACHIEVEMENTS) > 1000:
        sys.exit("Toplam puan 1000'i geçiyor")

    # 0) Listeden çıkanları sil (puanları serbest kalsın).
    keep = {a[0] for a in ACHIEVEMENTS}
    for vid, ach in existing.items():
        if vid in keep:
            continue
        print("SİL", vid)
        if upload:
            call("DELETE", f"/gameCenterAchievements/{ach['id']}")
    existing = {vid: ach for vid, ach in existing.items() if vid in keep}

    # 1) Var olanları güncelle (puan, gizlilik, metinler).
    for vid, points, hidden, *texts in ACHIEVEMENTS:
        ach = existing.get(vid)
        if ach is None:
            continue
        attrs = ach["attributes"]
        changes = {}
        if attrs.get("points") != points:
            changes["points"] = points
        if attrs.get("showBeforeEarned") != (not hidden):
            changes["showBeforeEarned"] = not hidden
        locs = {l["attributes"]["locale"]: l for l in get_all(f"/gameCenterAchievements/{ach['id']}/localizations?limit=50")}
        loc_changes = []
        for locale, col in LOCALES:
            loc = locs.get(locale)
            if loc is None:
                continue
            name, before, after = texts[col - 3]
            want = {"name": name, "beforeEarnedDescription": before, "afterEarnedDescription": after}
            diff = {k: v for k, v in want.items() if loc["attributes"].get(k) != v}
            if diff:
                loc_changes.append((locale, loc["id"], diff))
        if not changes and not loc_changes:
            continue
        print("GÜNCELLE", vid, changes, [(l, list(d)) for l, _, d in loc_changes])
        if not upload:
            continue
        if changes:
            call("PATCH", f"/gameCenterAchievements/{ach['id']}", {"data": {
                "type": "gameCenterAchievements", "id": ach["id"], "attributes": changes}})
        for _, loc_id, diff in loc_changes:
            call("PATCH", f"/gameCenterAchievementLocalizations/{loc_id}", {"data": {
                "type": "gameCenterAchievementLocalizations", "id": loc_id, "attributes": diff}})

    # 2) Eksikleri oluştur, dil ve görsel tamamla.
    for vid, points, hidden, *texts in ACHIEVEMENTS:
        png = os.path.join(BADGE_DIR, vid + ".png")
        if not os.path.exists(png):
            if upload:
                sys.exit(f"Görsel yok: {png}")
            print("GÖRSEL YOK", vid)
        if not upload:
            print(("VAR  " if vid in existing else "YENİ ") + vid)
            continue

        ach = existing.get(vid)
        if ach is None:
            ach = call("POST", "/gameCenterAchievements", {"data": {
                "type": "gameCenterAchievements",
                "attributes": {"referenceName": texts[0][0], "vendorIdentifier": vid, "points": points,
                               "showBeforeEarned": not hidden, "repeatable": False},
                "relationships": {"gameCenterDetail": rel("gameCenterDetails", detail_id)}}})["data"]
        locs = {l["attributes"]["locale"]: l for l in get_all(f"/gameCenterAchievements/{ach['id']}/localizations?limit=50")}
        for locale, col in LOCALES:
            name, before, after = (texts[0] if col == 3 else texts[1])
            loc = locs.get(locale)
            if loc is None:
                loc = call("POST", "/gameCenterAchievementLocalizations", {"data": {
                    "type": "gameCenterAchievementLocalizations",
                    "attributes": {"locale": locale, "name": name, "beforeEarnedDescription": before, "afterEarnedDescription": after},
                    "relationships": {"gameCenterAchievement": rel("gameCenterAchievements", ach["id"])}}})["data"]
            image = call("GET", f"/gameCenterAchievementLocalizations/{loc['id']}/gameCenterAchievementImage").get("data")
            if not image:
                upload_image(loc["id"], png)
        print("OK  ", vid)


main()
