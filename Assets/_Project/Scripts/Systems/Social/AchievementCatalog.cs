namespace BlobSurvivor.Systems.Social
{
    // Rozetler sayfasının listesi: Türkçe ad, koşul, gizli mi, sayaçlıysa hedef. Sıra = ekrandaki sıra (kolaydan zora).
    // Id'ler Achievements'ta; App Store Connect metinleri tools/asc_achievements.py'de (OYUN.md §10.1 ile aynı).
    public static class AchievementCatalog
    {
        public readonly struct Entry
        {
            public readonly string Id, Title, Condition;
            public readonly bool Hidden;
            public readonly int Target; // run'lar arası sayaç hedefi (0 = sayaçsız)

            public Entry(string id, string title, string condition, bool hidden = false, int target = 0)
            {
                Id = id; Title = title; Condition = condition; Hidden = hidden; Target = target;
            }
        }

        public static readonly Entry[] All =
        {
            new Entry(Achievements.FirstRun, "Afiyet Olsun", "İlk run'ını bitir"),
            new Entry(Achievements.QuickDeath, "Aperatif", "İlk dakikada öl", hidden: true),
            new Entry(Achievements.RobotDog, "Mama Saati", "Şehirde robot köpek yut"),
            new Entry(Achievements.RiotPolice, "Kalkan mı? Çatal Bıçak!", "Şehirde çevik kuvvet polisini yut"),
            new Entry(Achievements.MotorPolice, "Kask Zorunluymuş", "Şehirde motorlu polisi yut"),
            new Entry(Achievements.Split, "Ben, Ben ve Yine Ben", "Bölünme kartını al"),
            new Entry(Achievements.FerrisWheel, "Çark-ı Felek", "Dönme dolaba ya da yel değirmenine dönüş", hidden: true),
            new Entry(Achievements.Tank, "Tank Tatlısı", "Şehirde polis tankını alt et"),
            new Entry(Achievements.ReachDev, "Şehir Bana Dar", "Dev boyuna ulaş"),
            new Entry(Achievements.SlipDogs, "Dikkat Islak Zemin", "Kaygan Zemin'le şehirde toplam 20 robot köpek kaydır", target: Achievements.SlipDogsTarget),
            new Entry(Achievements.GasKills, "Kimse Görmedi", "Sindirim Gazı'yla toplam 50 düşman devir", hidden: true, target: Achievements.GasKillsTarget),
            new Entry(Achievements.Pedestrians, "Nüfus Sayımı Bozuldu", "Toplam 1.000 yaya yut", target: Achievements.PedestriansTarget),
            new Entry(Achievements.Cars, "Trafik Rahatladı", "Toplam 500 araç yut (her haritada)", target: Achievements.CarsTarget),
            new Entry(Achievements.CastleWall, "Kale Kapısı Açık", "Krallıkta kale surundan bir lokma al"),
            new Entry(Achievements.Checkpoint, "Kontrol Ettik, Yedik", "Gelecekte kontrol noktası kapısını yut"),
            new Entry(Achievements.Carts, "Saman Alerjisi", "Krallıkta toplam 50 at arabası yut", target: Achievements.CartsTarget),
            new Entry(Achievements.HoverCars, "Uçan Atıştırmalık", "Gelecekte toplam 200 hover araç yut", target: Achievements.HoverCarsTarget),
            new Entry(Achievements.Helicopter, "Pervaneli Dürüm", "Şehirde polis helikopterini yut"),
            new Entry(Achievements.Dragon, "Ejderha Kebabı", "Krallıkta ejderhayı yut"),
            new Entry(Achievements.Gunship, "Gelecek Lezzetli", "Gelecekte savaş dronunu yut"),
            new Entry(Achievements.FirstWin, "Kırıntı Bırakmadın", "Herhangi bir haritada kazan"),
            new Entry(Achievements.PoliceFeast, "Karakol Kahvaltısı", "Bir run'da 100 polis yut"),
            new Entry(Achievements.BlackHole, "Midede Olay Ufku", "Kara Delik evrimini aç"),
            new Entry(Achievements.FullyLoaded, "Full Paket", "3 aktif + 3 pasif slotun hepsi MAX"),
            new Entry(Achievements.NoDamage, "Kılı Bile Kıpırdamadı", "10 dakika boyunca hiç hasar alma"),
            new Entry("lnc_win_topik", "Rüzgar Gibi Geçti", "Topik ile kazan"),
            new Entry("lnc_win_miknato", "Çekim Merkezi", "Mıknato ile kazan"),
            new Entry("lnc_win_fisek", "Kutlamaya Değer", "Fişek ile kazan"),
            new Entry("lnc_win_dalcik", "Dayak Cennetten Çıkma", "Dalcık ile kazan"),
            new Entry("lnc_win_cano", "Sıfır Atık", "Cano ile kazan"),
            new Entry(Achievements.AllCharacters, "Aile Sofrası", "Tüm karakterleri aç"),
            new Entry(Achievements.WinAll, "Beşi Bir Yerde", "Beş karakterle de kazan", target: 5),
            new Entry(Achievements.WorldTour, "Dünya Turu", "Üç haritayı da kazan", target: 3),
            new Entry(Achievements.Coins, "Kumbara Patladı", "Run'larda toplam 100.000 coin topla", target: Achievements.CoinsTarget),
            new Entry(Achievements.Pedestrians2, "Kentsel Dönüşüm", "Toplam 5.000 yaya yut", target: Achievements.Pedestrians2Target),
            new Entry(Achievements.Cars2, "Trafik Tarihe Karıştı", "Toplam 2.500 araç yut (her haritada)", target: Achievements.Cars2Target),
            new Entry(Achievements.Coins2, "Kumbara Fabrikası", "Run'larda toplam 500.000 coin topla", target: Achievements.Coins2Target),
            new Entry(Achievements.Statue, "Heykel Kesildin", "Bir dakika kıpırdama", hidden: true),
            new Entry(Achievements.Combo, "Toplu Taşıma", "Bir saniyede 10 düşman devir", hidden: true),
            new Entry(Achievements.LastBite, "Son Lokma", "Canın %10'un altındayken kazan", hidden: true),
            new Entry(Achievements.NoPedestrians, "Yaya Dostu", "Tek yaya yemeden kazan"),
        };
    }
}
