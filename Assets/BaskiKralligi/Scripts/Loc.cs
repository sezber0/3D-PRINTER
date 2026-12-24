using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BaskiKralligi
{
    /// <summary>Oyundaki bütün yazılar ve çevirileri. Yeni yazı eklemek için tabloya bir satır ekle, kodda Loc.T("anahtar") kullan.
    /// Yeni dil eklemek için Codes ve Names'e bir öğe, tablodaki her satıra bir sütun ekle.</summary>
    public static class Loc
    {
        public static readonly string[] Codes = { "tr", "en", "de", "zh", "hi" };
        public static readonly string[] Names = { "Türkçe", "English", "Deutsch", "中文", "हिन्दी" };
        const int Hindi = 4;

        /// <summary>Seçili dilin sırası.</summary>
        public static int Current { get; private set; }

        //  anahtar             Türkçe, İngilizce, Almanca, Çince, Hintçe
        static readonly Dictionary<string, string[]> Table = new()
        {
            // malzemeler ve yükseltmeler (Türkçe adları Denge dosyasından gelir)
            { "material0", new[] { "Plastik", "Plastic", "Plastik", "塑料", "प्लास्टिक" } },
            { "material1", new[] { "Reçine", "Resin", "Harz", "树脂", "रेज़िन" } },
            { "material2", new[] { "Metal", "Metal", "Metall", "金属", "मेटल" } },
            { "material3", new[] { "Altın", "Gold", "Gold", "黄金", "गोल्ड" } },
            { "upgrade0", new[] { "Taşıma", "Carry", "Tragen", "携带", "क्षमता" } },
            { "upgrade1", new[] { "Hız", "Speed", "Tempo", "速度", "रफ़्तार" } },
            { "upgrade2", new[] { "Kazanç", "Earnings", "Gewinn", "收益", "कमाई" } },
            { "items", new[] { "{0} parça", "{0} items", "{0} Stück", "{0}件", "{0} चीज़ें" } },
            { "percent", new[] { "+%{0}", "+{0}%", "+{0} %", "+{0}%", "+{0}%" } },
            { "max", new[] { "Tamam", "Max", "Max", "满级", "पूरा" } },

            // yerdeki pedler
            { "pad.printer", new[] { "Yeni\nyazıcı", "New\nprinter", "Neuer\nDrucker", "新\n打印机", "नया\nप्रिंटर" } },
            { "pad.level", new[] { "Seviye\n{0}", "Level\n{0}", "Stufe\n{0}", "等级\n{0}", "लेवल\n{0}" } },
            { "pad.cashier", new[] { "Kasiyer\nal", "Hire\ncashier", "Kassierer\neinstellen", "雇\n收银员", "कैशियर\nरखें" } },
            { "pad.tillLevel", new[] { "Hızlı\nkasa {0}", "Faster\nregister {0}", "Schnelle\nKasse {0}", "加速\n收银台 {0}", "तेज़\nकाउंटर {0}" } },
            { "pad.till", new[] { "Yeni\nkasa", "New\nregister", "Neue\nKasse", "新\n收银台", "नया\nकाउंटर" } },
            { "pad.grow", new[] { "Yana\nbüyüt", "Expand\nshop", "Laden\nerweitern", "扩建\n店铺", "दुकान\nबढ़ाएँ" } },
            { "pad.room", new[] { "{0}\nodası", "{0}\nroom", "Raum\n{0}", "{0}\n车间", "{0}\nरूम" } },
            { "pad.branch", new[] { "Yeni\nşube", "New\nbranch", "Neue\nFiliale", "新\n分店", "नई\nशाखा" } },
            { "pad.worker", new[] { "İşçi\nal", "Hire\nworker", "Arbeiter\neinstellen", "雇\n工人", "कर्मचारी\nरखें" } },

            // üstteki hedef çubuğu
            { "goal.printer", new[] { "Yeni yazıcı", "New printer", "Neuer Drucker", "新打印机", "नया प्रिंटर" } },
            { "goal.level", new[] { "{0} yazıcı, seviye {1}", "{0} printer, level {1}", "{0}-Drucker, Stufe {1}", "{0}打印机 {1}级", "{0} प्रिंटर, लेवल {1}" } },
            { "goal.cashier", new[] { "Kasiyer", "Cashier", "Kassierer", "收银员", "कैशियर" } },
            { "goal.tillLevel", new[] { "Kasa, seviye {0}", "Register, level {0}", "Kasse, Stufe {0}", "收银台 {0}级", "काउंटर, लेवल {0}" } },
            { "goal.till", new[] { "Yeni kasa", "New register", "Neue Kasse", "新收银台", "नया काउंटर" } },
            { "goal.growRight", new[] { "Mağazayı sağa büyüt", "Expand to the right", "Rechts erweitern", "向右扩建", "दाईं ओर बढ़ाएँ" } },
            { "goal.growLeft", new[] { "Mağazayı sola büyüt", "Expand to the left", "Links erweitern", "向左扩建", "बाईं ओर बढ़ाएँ" } },
            { "goal.room", new[] { "{0} odası", "{0} room", "Raum: {0}", "{0}车间", "{0} रूम" } },
            { "goal.branch", new[] { "Yeni şube", "New branch", "Neue Filiale", "新分店", "नई शाखा" } },
            { "goal.worker", new[] { "Yeni işçi", "New worker", "Neuer Arbeiter", "新工人", "नया कर्मचारी" } },
            { "goal.none", new[] { "Dükkânı büyüt", "Grow the shop", "Laden ausbauen", "扩大店铺", "दुकान बढ़ाएँ" } },

            // büyük duyurular
            { "done.printer", new[] { "Yeni yazıcı!", "New printer!", "Neuer Drucker!", "新打印机！", "नया प्रिंटर!" } },
            { "done.levelMax", new[] { "En üst seviye!", "Max level!", "Höchste Stufe!", "已达满级！", "सबसे ऊँचा लेवल!" } },
            { "done.levelMore", new[] { "Daha çok baskı!", "More prints!", "Mehr Drucke!", "产量提升！", "ज़्यादा प्रिंट!" } },
            { "done.levelFast", new[] { "Hızlandı!", "Faster!", "Schneller!", "速度提升！", "रफ़्तार बढ़ी!" } },
            { "done.cashier", new[] { "Kasiyer işe başladı!", "Cashier hired!", "Kassierer eingestellt!", "收银员上岗了！", "कैशियर काम पर आ गया!" } },
            { "done.tillLevel", new[] { "Kasa hızlandı!", "Faster register!", "Kasse ist schneller!", "收银台加速了！", "काउंटर तेज़ हुआ!" } },
            { "done.till", new[] { "Yeni kasa açıldı!", "New register open!", "Neue Kasse offen!", "新收银台开张了！", "नया काउंटर खुला!" } },
            { "done.grow", new[] { "Mağaza büyüdü!", "Shop expanded!", "Laden erweitert!", "店铺扩大了！", "दुकान बड़ी हुई!" } },
            { "done.room", new[] { "{0} açıldı!", "{0} unlocked!", "{0} freigeschaltet!", "{0}已解锁！", "{0} अनलॉक!" } },
            { "done.branch", new[] { "{0}. şube! Kazanç ×{1}", "Branch {0}! Earnings ×{1}", "Filiale {0}! Gewinn ×{1}", "第{0}家分店！收益 ×{1}", "शाखा {0}! कमाई ×{1}" } },
            { "done.worker", new[] { "İşçi işe başladı!", "Worker hired!", "Arbeiter eingestellt!", "工人上岗了！", "कर्मचारी काम पर आ गया!" } },
            { "idle", new[] { "Sen yokken +{0}", "While you were away +{0}", "Während du weg warst +{0}", "离线收益 +{0}", "आपकी गैरहाज़िरी में +{0}" } },
            { "turbo", new[] { "Turbo!", "Turbo!", "Turbo!", "加速！", "टर्बो!" } },
            { "turbo.left", new[] { "Turbo {0} sn", "Turbo {0} s", "Turbo {0} s", "加速 {0}秒", "टर्बो {0} से." } },
            { "vip", new[] { "VIP müşteri! ×{0}", "VIP customer! ×{0}", "VIP-Kunde! ×{0}", "VIP顾客！×{0}", "VIP ग्राहक! ×{0}" } },
            { "hint", new[] { "Sürükle, topla, sat!", "Drag, collect, sell!", "Ziehen, holen, verkaufen!", "拖动、收集、出售！", "खींचो, उठाओ, बेचो!" } },

            // menü
            { "menu.resume", new[] { "Devam et", "Continue", "Weiter", "继续", "जारी रखें" } },
            { "menu.language", new[] { "Dil: {0}", "Language: {0}", "Sprache: {0}", "语言：{0}", "भाषा: {0}" } },
            { "menu.pickLanguage", new[] { "Dil seç", "Choose language", "Sprache wählen", "选择语言", "भाषा चुनें" } },
            { "menu.soundOn", new[] { "Ses: açık", "Sound: on", "Ton: an", "声音：开", "आवाज़: चालू" } },
            { "menu.soundOff", new[] { "Ses: kapalı", "Sound: off", "Ton: aus", "声音：关", "आवाज़: बंद" } },
            { "menu.reset", new[] { "Baştan başla", "Start over", "Neu beginnen", "重新开始", "फिर से शुरू करें" } },
            { "menu.resetSure", new[] { "Emin misin? Her şey silinir", "Sure? Everything is erased", "Sicher? Alles wird gelöscht", "确定吗？所有进度将被清除", "पक्का? सब कुछ मिट जाएगा" } },
            { "menu.info", new[] {
                "{0} ürün satıldı, {1} işçi, {2} kasa çalışıyor. İlerlemen bu cihazda saklanır.",
                "{0} items sold. Workers: {1}, registers: {2}. Your progress is saved on this device.",
                "{0} Artikel verkauft. Arbeiter: {1}, Kassen: {2}. Dein Fortschritt wird auf diesem Gerät gespeichert.",
                "已售出{0}件商品，工人{1}名，收银台{2}个。进度保存在本设备上。",
                "{0} चीज़ें बिकीं। कर्मचारी: {1}, काउंटर: {2}। आपकी प्रगति इसी डिवाइस पर सेव रहती है।" } },

            // şubeler
            { "branch", new[] { "{0}. şube", "Branch {0}", "Filiale {0}", "第{0}分店", "शाखा {0}" } },
            { "map.title", new[] { "Şubelerin", "Your branches", "Deine Filialen", "你的分店", "आपकी शाखाएँ" } },
            { "map.locked", new[] { "Son şubede Altın odasını büyütünce açılır", "Expand the Gold room in your last branch", "Goldraum in der letzten Filiale ausbauen", "扩建最后一家分店的黄金车间后解锁", "आख़िरी शाखा का गोल्ड रूम बढ़ाने पर खुलेगी" } },
            { "map.here", new[] { "{0} altın", "{0} coins", "{0} Gold", "{0}金币", "{0} सिक्के" } },
            { "map.running", new[] { "{0} altın, çalışıyor", "{0} coins, running", "{0} Gold, läuft", "{0}金币，营业中", "{0} सिक्के, चालू" } },
            { "map.idle", new[] { "{0} altın, çalışan yok", "{0} coins, no staff", "{0} Gold, kein Personal", "{0}金币，无员工", "{0} सिक्के, कर्मचारी नहीं" } },
            { "map.youAreHere", new[] { "Buradasın", "Here", "Hier", "当前", "यहाँ" } },
            { "map.go", new[] { "Git", "Go", "Los", "前往", "जाएँ" } },
            { "card.full", new[] { "Dolu!", "Full!", "Voll!", "已满！", "भर गया!" } },
            { "card.noStaff", new[] { "Çalışan yok", "No staff", "Kein Personal", "无员工", "कर्मचारी नहीं" } },
            { "close", new[] { "Kapat", "Close", "Schließen", "关闭", "बंद करें" } },
        };

        // Büyük sayıların kısaltmaları, büyükten küçüğe
        static readonly (double, string)[][] Units =
        {
            new[] { (1e12, "T"), (1e9, "Mr"), (1e6, "M"), (1e3, "K") },
            new[] { (1e12, "T"), (1e9, "B"), (1e6, "M"), (1e3, "K") },
            new[] { (1e12, "Bio"), (1e9, "Mrd"), (1e6, "M"), (1e3, "K") },
            new[] { (1e12, "万亿"), (1e8, "亿"), (1e4, "万") },
            new[] { (1e12, "LCr"), (1e7, "Cr"), (1e5, "L"), (1e3, "K") },
        };

        static readonly Dictionary<string, char> clusters = new();
        static int longest;

        static Loc()
        {
            var list = HindiFont.Clusters.Split(' ');
            for (int i = 0; i < list.Length; i++)
            {
                clusters[list[i]] = (char)(HindiFont.First + i);
                longest = Math.Max(longest, list[i].Length);
            }
            foreach (var row in Table.Values) row[Hindi] = Shape(row[Hindi]);
            Names[Hindi] = Shape(Names[Hindi]);
        }

        /// <summary>Kayıttaki dili açar. Kayıtta dil yoksa cihazın dili, o da desteklenmiyorsa İngilizce kullanılır.</summary>
        public static void Use(string code)
        {
            int i = Array.IndexOf(Codes, code);
            Current = i >= 0 ? i : Device();
        }

        static int Device() => Application.systemLanguage switch
        {
            SystemLanguage.Turkish => 0,
            SystemLanguage.German => 2,
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => 3,
            SystemLanguage.Hindi => 4,
            _ => 1
        };

        public static string T(string key)
        {
            if (Table.TryGetValue(key, out var row)) return row[Current];
            Debug.LogWarning("Çevirisi olmayan yazı: " + key);
            return key;
        }
        public static string T(string key, params object[] args) => string.Format(T(key), args);

        public static string Material(Balance b, int i) => Current == 0 ? b.materials[i].name : T("material" + i);
        public static string Upgrade(Balance b, int i) => Current == 0 ? b.upgrades[i].name : T("upgrade" + i);

        /// <summary>Seçili dile göre kısa sayı: 1,5K / 1.5K / 1.5万 / 1.5L.</summary>
        public static string Number(double n)
        {
            n = Math.Floor(n + 1e-6);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var (d, unit) in Units[Current])
            {
                if (n < d) continue;
                string s = (Math.Floor(n / d * 10) / 10).ToString(n / d < 100 ? "0.#" : "0", inv);
                return (Current == 0 || Current == 2 ? s.Replace('.', ',') : s) + unit;
            }
            return n.ToString("0", inv);
        }

        /// <summary>Unity'nin yazı bileşeni Hintçe harfleri birleştiremez. Her heceyi, yazı tipindeki hazır birleşik karakterle değiştirir.</summary>
        static string Shape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length;)
            {
                int n = s[i] < 'ऀ' || s[i] > 'ॿ' ? 0 : Math.Min(longest, s.Length - i);
                char c = s[i];
                while (n > 0 && !clusters.TryGetValue(s.Substring(i, n), out c)) n--;
                sb.Append(n > 0 ? c : s[i]);
                i += Math.Max(n, 1);
            }
            return sb.ToString();
        }
    }
}
