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
            new Entry(Achievements.RobotDog, "Mama Saati", "Robot köpek yut"),
            new Entry(Achievements.RiotPolice, "Kalkan mı? Çatal Bıçak!", "Çevik kuvvet polisini yut"),
            new Entry(Achievements.MotorPolice, "Kask Zorunluymuş", "Motorlu polisi yut"),
            new Entry(Achievements.Split, "Ben, Ben ve Yine Ben", "Bölünme kartını al"),
            new Entry(Achievements.FerrisWheel, "Çark-ı Felek", "Dönme dolaba ya da yel değirmenine dönüş", hidden: true),
            new Entry(Achievements.Tank, "Tank Tatlısı", "Polis tankını alt et"),
            new Entry(Achievements.ReachDev, "Şehir Bana Dar", "Dev boyuna ulaş"),
            new Entry(Achievements.SlipDogs, "Dikkat Islak Zemin", "Kaygan Zemin'de toplam 20 robot köpek kaydır", target: Achievements.SlipDogsTarget),
            new Entry(Achievements.GasKills, "Kimse Görmedi", "Sindirim Gazı'yla toplam 50 düşman devir", hidden: true, target: Achievements.GasKillsTarget),
            new Entry(Achievements.Pedestrians, "Nüfus Sayımı Bozuldu", "Toplam 1.000 yaya yut", target: Achievements.PedestriansTarget),
            new Entry(Achievements.Cars, "Trafik Rahatladı", "Toplam 500 araba yut", target: Achievements.CarsTarget),
            new Entry(Achievements.Helicopter, "Pervaneli Dürüm", "Polis helikopterini yut"),
            new Entry(Achievements.FirstWin, "Kırıntı Bırakmadın", "Oyunu kazan"),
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
            new Entry(Achievements.Coins, "Kumbara Patladı", "Run'larda toplam 100.000 coin topla", target: Achievements.CoinsTarget),
        };
    }
}
