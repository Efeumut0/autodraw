using System.Collections.Generic;

namespace Autodraw;

public partial class Loc
{
    public static readonly Dictionary<string, (string En, string Tr)> Texts = new()
    {
        // Main window
        ["AutoDrawTitle"] = ("AutoDraw Open Beta", "AutoDraw Açık Beta"),
        ["UpdateDownloading"] = ("Downloading v{0}: {1}%", "v{0} iniyor: %{1}"),
        ["UpdateReady"] = ("v{0} is ready, restart", "v{0} hazır, yeniden başlat"),
        ["UpdateConfirm"] = ("The open image will be closed. Click again", "Açık resim kapanacak. Bir daha tıkla"),
        ["UpdateDone"] = ("Updated to v{0}", "v{0} sürümüne güncellendi"),
        ["UpdateChecking"] = ("Looking for a new version...", "Yeni sürüm aranıyor..."),
        ["UpdateNone"] = ("v{0} is the newest version.", "En yeni sürümdesin: v{0}"),
        ["UpdateWaiting"] = ("v{0} is ready. It opens after a restart.", "v{0} hazır. Program yeniden başlayınca açılır."),
        ["UpdateNoConnection"] = ("GitHub could not be reached. Check your internet connection.", "GitHub'a ulaşılamadı. İnternet bağlantını kontrol et."),
        ["UpdateNoAccess"] = (
            "The new version cannot be saved in the folder of the program. Move AutoDraw to another folder, for example the desktop:\n{0}",
            "Yeni sürüm programın klasörüne yazılamıyor. AutoDraw'u başka bir klasöre, örneğin masaüstüne taşı:\n{0}"),
        ["UpdateDamaged"] = ("The new version was not downloaded correctly, so it was not used.", "Yeni sürüm düzgün inmedi, bu yüzden kullanılmadı."),
        ["UpdateNotInstalled"] = (
            "v{0} could not be put in place, so the old version was kept. Try again with the button.",
            "v{0} yerine konamadı, eski sürüm korundu. Düğmeyle yeniden deneyebilirsin."),
        ["UpdateFromSource"] = ("This copy was built from the source code, so it does not update itself.", "Bu kopya kaynak koddan derlendi, kendini güncellemez."),
        ["AutoUpdate"] = ("Update automatically", "Otomatik güncelle"),
        ["CheckUpdate"] = ("Check now", "Şimdi kontrol et"),
        ["Tip_AutoUpdate"] = (
            "Looks for a new version on GitHub when the program starts and every 4 hours, and downloads it.\n\nThe program restarts by itself if no image is open and you are not using it. Otherwise the new version waits until you close the program. Your settings are kept.",
            "Program açılınca ve 4 saatte bir GitHub'da yeni sürüm arar, bulursa indirir.\n\nAçık resim yoksa ve programı o an kullanmıyorsan kendisi yeniden başlar. Yoksa yeni sürüm, programı kapatmanı bekler. Ayarların korunur."),
        ["Tip_CheckUpdate"] = (
            "Looks for a new version right now. This also works while the automatic updates are off.",
            "Yeni sürüm var mı diye hemen bakar. Otomatik güncelleme kapalıyken de çalışır."),
        ["Tip_UpdateDownloading"] = ("The new version is being downloaded. You can go on working.", "Yeni sürüm indiriliyor. Bu sırada çalışmaya devam edebilirsin."),
        ["Tip_UpdateReady"] = (
            "Click to restart with the new version. If you do nothing, it is used the next time you open the program.",
            "Tıklarsan program yeni sürümle yeniden açılır. Tıklamazsan bir sonraki açılışta yeni sürüm gelir."),
        ["Tip_UpdateDone"] = ("Click to read what is new.", "Yenilikleri okumak için tıkla."),
        ["LanguageButton"] = ("English", "Türkçe"),
        ["PasteImage"] = ("_Paste Image", "_Resim Yapıştır"),
        ["MainTab1"] = ("General", "Genel"),
        ["MainTab2"] = ("Filters", "Filtreler"),
        ["MainTab3"] = ("Configs", "Kayıtlar"),
        ["MainTabAutomation"] = ("Automation", "Otomasyon"),
        ["GeneralInterval"] = ("Interval", "Piksel Aralığı"),
        ["GeneralClickDelay"] = ("Click Delay", "Tık Gecikmesi"),
        ["GeneralLuminanceThreshold"] = ("Luminance Threshold", "Parlaklık Eşiği"),
        ["Minimum"] = ("Minimum", "En az"),
        ["Maximum"] = ("Maximum", "En çok"),
        ["GeneralAlphaThreshold"] = ("Alpha Threshold", "Saydamlık Eşiği"),
        ["GeneralDrawAlgorithm"] = ("Draw Algorithm", "Çizim Yöntemi"),
        ["AlgorithmDFS"] = ("DFS", "DFS (kesintisiz)"),
        ["AlgorithmEdgeTraversal"] = ("Edge-Following", "Kenar Takibi"),
        ["FDBypass"] = ("Free Draw Bypass", "Free Draw Modu"),
        ["FiltersGeneral"] = ("General Filters", "Genel Filtreler"),
        ["FiltersPattern"] = ("Pattern Filters", "Desen Filtreleri"),
        ["FiltersExperimental"] = ("Experimental Filters", "Deneysel Filtreler"),
        ["Invert"] = ("Invert", "Ters Çevir"),
        ["Outline"] = ("Outline", "Dış Hat"),
        ["Crosshatch"] = ("Crosshatch", "Kareli Tarama"),
        ["Dcrosshatch"] = ("Diagonal Crosshatch", "Çapraz Tarama"),
        ["StripesHorizontal"] = ("Horizontal Stripes", "Yatay Çizgiler"),
        ["StripesVertical"] = ("Vertical Stripes", "Dikey Çizgiler"),
        ["BSS"] = ("Border", "Resim Çerçevesi"),
        ["OutlineShader"] = ("Outer Outline", "Dıştan Kontur"),
        ["InlineShader"] = ("Inner Outline", "İçten Kontur"),
        ["InlineBorderShader"] = ("Border Inside Shape", "Şekil İçi Çerçeve"),
        ["ES"] = ("Erosion", "İnceltme"),
        ["UnlockAspectRatio"] = ("Unlock Aspect Ratio", "En-Boy Oranını Serbest Bırak"),
        ["ConfigSelected"] = ("Selected Config", "Seçili Kayıt"),
        ["ConfigLoad"] = ("Load Config", "Kaydı Yükle"),
        ["ProcessIMG"] = ("Process Image", "Resmi İşle"),
        ["BeginDraw"] = ("Begin Drawing", "Çizime Başla"),
        ["Width"] = ("Width", "Genişlik"),
        ["Height"] = ("Height", "Yükseklik"),
        ["Scale"] = ("Scale", "Ölçek"),
        ["MenuAI"] = ("AI Generation", "Yapay Zekâ ile Resim Üret"),
        ["MenuSave"] = ("Save Image", "Resmi Kaydet"),
        ["MenuClear"] = ("Clear Image", "Resmi Temizle"),
        ["AddNewAction"] = ("Add New Action", "Yeni Eylem Ekle"),

        // Main window explanations
        ["Tip_LanguageButton"] = (
            "Current language: English.\n\nClick to switch the whole interface to Turkish. Your choice is remembered the next time you open AutoDraw.",
            "Geçerli dil: Türkçe.\n\nTüm arayüzü İngilizceye çevirmek için tıkla. Seçimin hatırlanır, programı bir sonraki açışında aynı dille başlar."),
        ["Tip_SettingsButton"] = (
            "Opens the settings: shortcut keys, themes, folders, logging and the AI key.",
            "Ayarları açar: kısayol tuşları, temalar, klasörler, günlük kaydı ve yapay zekâ anahtarı."),
        ["Tip_DevButton"] = (
            "Version number. Click it to open the developer tools, where you can measure how fast images are processed.",
            "Sürüm numarası. Tıklarsan geliştirici araçları açılır; orada resim işleme hızını ölçebilirsin."),
        ["Tip_ImagePreview"] = (
            "Shows your image. After you press \"Process Image\" it shows exactly what will be drawn: black parts are drawn, white parts are skipped. With a palette from the Advanced tab, it shows the finished picture, and parts in the background colour are skipped.\n\nMouse wheel: zoom\nDouble click: show the whole image\nRight click: AI generation, save or clear\nCtrl+V: paste an image, an image file or a web address\nCtrl+O: open, Ctrl+S: save the processed image",
            "Resmini gösterir. \"Resmi İşle\" düğmesine bastıktan sonra tam olarak neyin çizileceğini görürsün: siyah yerler çizilir, beyaz yerler atlanır. Gelişmiş sekmesindeki palet kullanılıyorsa resmin bitmiş hâlini görürsün; zemin rengindeki yerler atlanır.\n\nFare tekerleği: yakınlaştır\nÇift tık: resmin tamamını göster\nSağ tık: yapay zekâ ile üret, kaydet veya temizle\nCtrl+V: resim, resim dosyası ya da internet adresi yapıştır\nCtrl+O: aç, Ctrl+S: işlenmiş resmi kaydet"),
        ["Tip_SizeSlider"] = (
            "Changes the size of the drawing, as a percentage of the original image.\n\nOne image pixel is one screen pixel, so a bigger image takes much longer: doubling the size means about four times as many pixels.",
            "Çizimin boyutunu, özgün resmin yüzdesi olarak değiştirir.\n\nResimdeki bir piksel ekranda bir pikseldir. Bu yüzden büyük resim çok daha uzun sürer: boyutu iki katına çıkarmak yaklaşık dört kat fazla piksel demektir."),
        ["Tip_PercentageNumber"] = (
            "Size as a percentage of the original image. You can type a value from 1 to 500. No side can be larger than 4096 pixels.",
            "Özgün resme göre boyut yüzdesi. 1 ile 500 arasında bir değer yazabilirsin. Hiçbir kenar 4096 pikselden büyük olamaz."),
        ["Tip_WidthInput"] = (
            "Width of the drawing in pixels. The height follows automatically, unless \"Unlock Aspect Ratio\" is on in the Filters tab.",
            "Çizimin piksel olarak genişliği. Filtreler sekmesindeki \"En-Boy Oranını Serbest Bırak\" açık değilse yükseklik kendiliğinden ayarlanır."),
        ["Tip_HeightInput"] = (
            "Height of the drawing in pixels. The width follows automatically, unless \"Unlock Aspect Ratio\" is on in the Filters tab.",
            "Çizimin piksel olarak yüksekliği. Filtreler sekmesindeki \"En-Boy Oranını Serbest Bırak\" açık değilse genişlik kendiliğinden ayarlanır."),
        ["Tip_WidthLock"] = (
            "Locks the width at its current value. It then stays the same when you change the size or open another image. Useful when the canvas you draw on always has the same width.\n\nClick again to unlock.",
            "Genişliği şu anki değerinde kilitler. Boyutu değiştirsen de başka resim açsan da aynı kalır. Çizim yaptığın tuvalin genişliği hep aynıysa işe yarar.\n\nKilidi açmak için tekrar tıkla."),
        ["Tip_HeightLock"] = (
            "Locks the height at its current value. It then stays the same when you change the size or open another image. Useful when the canvas you draw on always has the same height.\n\nClick again to unlock.",
            "Yüksekliği şu anki değerinde kilitler. Boyutu değiştirsen de başka resim açsan da aynı kalır. Çizim yaptığın tuvalin yüksekliği hep aynıysa işe yarar.\n\nKilidi açmak için tekrar tıkla."),
        ["Tip_Interval"] = (
            "How long to wait after each pixel. This sets the drawing speed: smaller is faster.\n\nThe unit is 100 nanoseconds, so 10000 = 1 millisecond per pixel. With the default of 7500, 100,000 pixels take about 75 seconds.\n\nIf lines come out broken or parts are missing, the game cannot keep up: raise this value.",
            "Her pikselden sonra ne kadar bekleneceği. Çizim hızını bu belirler: küçük değer daha hızlıdır.\n\nBirimi 100 nanosaniyedir, yani 10000 = piksel başına 1 milisaniye. Varsayılan 7500 ile 100.000 piksel yaklaşık 75 saniye sürer.\n\nÇizgiler kopuk çıkıyor ya da bazı yerler eksik kalıyorsa oyun yetişemiyordur: bu değeri yükselt."),
        ["Tip_ClickDelay"] = (
            "Total waiting time, in milliseconds, around each separate piece of the drawing: moving to it, pressing the button and releasing it.\n\nWith 600, an image with 1000 separate pieces waits 10 minutes in total. If your image has many small dots, lower this value to finish much sooner.\n\nIf pieces get joined by unwanted lines, or the beginning of lines is missing, raise it.",
            "Çizimin her ayrı parçası için toplam bekleme süresi (milisaniye): parçaya gitme, tuşa basma ve bırakma.\n\nDeğer 600 iken 1000 ayrı parçalı bir resimde toplam 10 dakika beklenir. Resminde çok sayıda küçük nokta varsa bu değeri düşürmek çizimi çok kısaltır.\n\nParçalar istenmeyen çizgilerle birleşiyorsa ya da çizgilerin başı eksik çıkıyorsa yükselt."),
        ["Tip_Luminance"] = (
            "Chooses which parts of the image are drawn, by brightness. 0 is black, 255 is white. Everything between the minimum and the maximum is drawn.\n\nMinimum 0, maximum 128: draws the dark half (default).\nRaise the maximum: more, lighter parts are drawn.\nRaise the minimum: the darkest parts are left out.\n\nTurn the mouse wheel over a box to change it by 2 and see the result at once.",
            "Resmin hangi kısımlarının çizileceğini parlaklığa göre seçer. 0 siyah, 255 beyazdır. En az ile en çok arasında kalan her yer çizilir.\n\nEn az 0, en çok 128: koyu yarı çizilir (varsayılan).\nEn çok değerini yükselt: daha açık yerler de çizilir.\nEn az değerini yükselt: en koyu yerler atlanır.\n\nKutunun üzerinde fare tekerleğini çevirirsen değer ikişer değişir, sonuç hemen görünür."),
        ["Tip_Alpha"] = (
            "For images with a transparent background. Pixels that are more transparent than this are not drawn. 0 is fully transparent, 255 is fully opaque.\n\nIf the transparent background gets drawn as a black block, raise this value. If soft edges are missing, lower it. It makes no difference for photos and JPG files.\n\nTurn the mouse wheel over a box to change it by 2 and see the result at once.",
            "Arka planı saydam resimler içindir. Bu değerden daha saydam olan pikseller çizilmez. 0 tamamen saydam, 255 tamamen opaktır.\n\nSaydam arka plan siyah blok olarak çiziliyorsa değeri yükselt. Yumuşak kenarlar eksik kalıyorsa düşür. Fotoğraflarda ve JPG dosyalarında bir etkisi yoktur.\n\nKutunun üzerinde fare tekerleğini çevirirsen değer ikişer değişir, sonuç hemen görünür."),
        ["Tip_Algorithm"] = (
            "The order in which the pixels are drawn.\n\nDFS: draws every connected shape in one go without releasing the button. Usually the best choice. It sometimes travels back over parts that are already drawn.\n\nEdge-Following: follows the edges and never travels back, but presses the button again for every short line. Looks more natural on line art; with a high click delay it can be much slower.",
            "Piksellerin hangi sırayla çizileceği.\n\nDFS (kesintisiz): birbirine bağlı her şekli tuşu bırakmadan tek seferde çizer. Çoğu zaman en iyi seçimdir. Bazen çizilmiş yerlerin üzerinden geri döner.\n\nKenar Takibi: kenarları izler ve hiç geri dönmez, ama her kısa çizgi için tuşa yeniden basar. Çizgi resimlerde daha doğal görünür; tık gecikmesi yüksekse çok daha yavaş olabilir."),
        ["Tip_AlgorithmDFS"] = (
            "Draws every connected shape in one go, without releasing the mouse button. This is the best choice for most pictures, especially filled shapes.\n\nTo reach a part that is still empty, it sometimes travels back over parts that are already drawn. You can skip this with the skip key or turn it off in the settings.\n\nChoose this if you are not sure.",
            "Birbirine bağlı her şekli, fare tuşunu bırakmadan tek seferde çizer. Çoğu resimde, özellikle içi dolu şekillerde en iyi seçimdir.\n\nBoş kalan bir yere ulaşmak için bazen çizilmiş yerlerin üzerinden geri döner. Bunu atlama tuşuyla geçebilir ya da ayarlardan kapatabilirsin.\n\nEmin değilsen bunu seç."),
        ["Tip_AlgorithmEdgeTraversal"] = (
            "Follows the edges of the shapes with many short lines, a bit like drawing by hand. It looks more natural on line art and never travels back over drawn parts.\n\nThe mouse button is pressed again for every short line, and the click delay is waited each time. That can make it much slower than DFS: lower the click delay if it takes too long.",
            "Şekillerin kenarlarını elle çizer gibi çok sayıda kısa çizgiyle izler. Çizgi resimlerde daha doğal görünür ve çizilmiş yerlerin üzerinden geri dönmez.\n\nHer kısa çizgi için fare tuşuna yeniden basılır ve her seferinde tık gecikmesi kadar beklenir. Bu yüzden DFS'den çok daha yavaş olabilir: çok uzun sürüyorsa tık gecikmesini düşür."),
        ["Tip_FreeDraw"] = (
            "Only for the Roblox game \"Free Draw\", which stops very long lines and very quick strokes. When on, long lines are split and every line takes a minimum time. Both numbers can be changed in the part that opens below.\n\nLeave it off everywhere else: it only makes drawing slower.",
            "Yalnızca Roblox'taki \"Free Draw\" oyunu içindir; bu oyun çok uzun çizgileri ve çok hızlı darbeleri durdurur. Açıkken uzun çizgiler bölünür, her çizgi de en az belli bir süre sürer. İki sayıyı da altta açılan bölümden değiştirebilirsin.\n\nBaşka yerlerde kapalı tut: çizimi yavaşlatmaktan başka işe yaramaz."),
        ["KoleativeMode"] = ("Koleative Mode", "Koleative Modu"),
        ["Tip_Koleative"] = (
            "Only for the browser game \"Koleative\". Its settings open below. It cannot be on together with the Free Draw mode.\n\nThe Advanced tab can then read the colours of the game from the screen.",
            "Yalnızca tarayıcı oyunu \"Koleative\" içindir. Ayarları altta açılır. Free Draw moduyla aynı anda açık olamaz.\n\nBu mod açıkken Gelişmiş sekmesi oyundaki renkleri ekrandan okuyabilir."),
        ["KoleativeStable"] = (
            "Switch on \"Stable Brush\" in the menu of the game, otherwise fast lines get thin.",
            "Oyunun menüsünden \"Stable Brush\" ayarını aç, yoksa hızlı çizgiler incelir."),
        ["ModeSplit"] = ("Split lines every (pixels):", "Çizgiyi bölme aralığı (piksel):"),
        ["Tip_ModeSplit"] = (
            "Releases the button and presses it again after this many pixels of one line. If the game loses a line, less of the drawing is missing.\n\n0: lines are never split.",
            "Tek çizgide bu kadar pikselden sonra tuşu bırakıp yeniden basar. Oyun bir çizgiyi kaçırırsa çizimin daha az yeri eksik kalır.\n\n0: çizgiler hiç bölünmez."),
        ["ModeTime"] = ("Shortest time per line (ms):", "Çizgi başına en az süre (ms):"),
        ["Tip_ModeTime"] = (
            "A line that is finished sooner waits until this time is over, for games that skip very quick lines. 1000 is one second.\n\n0: no waiting. Pictures with many short lines take much longer with a high number.",
            "Daha erken biten çizgi bu süre dolana kadar bekler. Çok hızlı çizgileri atlayan oyunlar içindir. 1000 bir saniyedir.\n\n0: bekleme yok. Çok sayıda kısa çizgisi olan resimler yüksek sayıda çok daha uzun sürer."),
        ["ModeSpacing"] = ("Distance between points (pixels):", "Noktaların arası (piksel):"),
        ["Tip_ModeSpacing"] = (
            "The game connects the points of a line itself. With 4, AutoDraw goes up to 4 pixels at a time where the line is straight enough, so long lines finish much sooner. Curves keep their shape.\n\n1: every pixel is visited. With more than 1, switch on \"Stable Brush\" in the menu of the game, otherwise the lines get thin.",
            "Oyun çizginin noktalarını kendisi birleştirir. 4 iken AutoDraw, çizgi yeterince düzse 4 piksele kadar birden ilerler; uzun çizgiler çok daha çabuk biter. Kıvrımların şekli bozulmaz.\n\n1: her pikselden tek tek geçilir. 1'den büyükse oyunun menüsünden \"Stable Brush\" ayarını aç, yoksa çizgiler incelir."),
        ["KoleativeHint"] = (
            "In the game: Ink Pen, opacity 100%, \"Stable Brush\" on in the menu, zoom unchanged. The brush size below is then the same number as \"Size\" in the game.",
            "Oyunda: Ink Pen, saydamlık (Opacity) %100, menüde \"Stable Brush\" açık, yakınlaştırma değişmemiş olsun. O zaman aşağıdaki fırça kalınlığı, oyundaki \"Size\" ile aynı sayıdır."),
        ["KoleativeFind"] = ("Find the colours of the game", "Oyundaki renkleri bul"),
        ["Tip_KoleativeFind"] = (
            "Looks for the brush panel on the screen and adds its 10 colours with their places. Your list of colours is replaced.\n\nOpen \"Brushes\" in the game first and leave it visible. AutoDraw looks for the colours again before every new drawing, so the browser window may be moved in between.",
            "Ekranda fırça panelini arar, 10 rengi yerleriyle birlikte ekler. Buradaki renk listesinin yerine geçer.\n\nÖnce oyunda \"Brushes\" panelini aç, açık ve görünür kalsın. AutoDraw her yeni çizimden önce renkleri yeniden arar; arada tarayıcı penceresini taşıyabilirsin."),
        ["KoleativeFound"] = (
            "{0} of {1} colours found. Switch off the ones you do not want to use below.",
            "{0} / {1} renk bulundu. Kullanmak istemediklerini aşağıdan kapat."),
        ["ErrorKoleativePanel"] = (
            "The colours of Koleative are not visible on the screen. Open \"Brushes\" at the top left of the game, make sure that no window or preview covers it, and try again.",
            "Koleative'in renkleri ekranda görünmüyor. Oyunun sol üstündeki \"Brushes\" panelini aç, üstünü başka bir pencere ya da önizleme kapatmasın, sonra yeniden dene."),
        ["HumanLike"] = ("Human-like movement (0-100)", "İnsansı hareket (0-100)"),
        ["Tip_HumanLike"] = (
            "Moves the mouse like a hand would, so it is hard to tell apart from a person watching. The mouse goes to each line along a bent, shaky path, speeds up in the middle and slows at the ends, pauses now and then, and draws with a small tremor. This changes the picture a little: lines come out slightly uneven.\n\n0: off, the mouse moves as usual\n30: light, barely visible\n60: clearly human\n100: strong, most uneven\n\nOnly works with Koleative mode on.",
            "Fareyi bir el gibi hareket ettirir; izleyen biri insandan ayırt edemesin diye. Fare her çizgiye eğri ve titrek bir yolla gider, ortada hızlanıp uçlarda yavaşlar, arada durur, çizerken de hafif titrer. Bu, resmi biraz değiştirir: çizgiler az da olsa yamuk çıkar.\n\n0: kapalı, fare her zamanki gibi gider\n30: hafif, zor fark edilir\n60: belirgin şekilde insansı\n100: güçlü, en yamuk\n\nYalnızca Koleative modu açıkken çalışır."),
        ["Tip_Invert"] = (
            "Swaps what is drawn and what is skipped: light parts are drawn and dark parts are left empty. Use it for white drawings on a dark background.\n\nPress \"Process Image\" to apply.",
            "Çizilen ve atlanan yerleri değiştirir: açık yerler çizilir, koyu yerler boş kalır. Koyu zemin üzerindeki beyaz çizimler için kullan.\n\nUygulamak için \"Resmi İşle\"ye bas."),
        ["Tip_Outline"] = (
            "Draws only the one pixel wide edge of every shape and leaves the inside empty. Much faster than filling shapes completely.\n\nPress \"Process Image\" to apply.",
            "Her şeklin yalnızca bir piksellik kenarını çizer, içini boş bırakır. Şekilleri tamamen doldurmaktan çok daha hızlıdır.\n\nUygulamak için \"Resmi İşle\"ye bas."),
        ["Tip_Crosshatch"] = (
            "Fills shapes with a square grid instead of solid colour. Looks lighter and is drawn faster. Can be combined with Outline.",
            "Şekilleri düz renk yerine kare ızgarayla doldurur. Daha açık görünür ve daha hızlı çizilir. Dış Hat ile birlikte kullanılabilir."),
        ["Tip_DiagCross"] = (
            "Fills shapes with crossing diagonal lines instead of solid colour, like hand shading. Can be combined with Outline.",
            "Şekilleri düz renk yerine kesişen çapraz çizgilerle doldurur, elle tarama gibi görünür. Dış Hat ile birlikte kullanılabilir."),
        ["Tip_Horizontal"] = (
            "Fills shapes with horizontal lines. The number is the distance between two lines in pixels: 5 draws every fifth row. 0 turns it off, 1 fills everything.",
            "Şekilleri yatay çizgilerle doldurur. Sayı, iki çizgi arasındaki piksel mesafesidir: 5 yazarsan her beşinci satır çizilir. 0 kapatır, 1 her yeri doldurur."),
        ["Tip_Vertical"] = (
            "Fills shapes with vertical lines. The number is the distance between two lines in pixels: 5 draws every fifth column. 0 turns it off, 1 fills everything.",
            "Şekilleri dikey çizgilerle doldurur. Sayı, iki çizgi arasındaki piksel mesafesidir: 5 yazarsan her beşinci sütun çizilir. 0 kapatır, 1 her yeri doldurur."),
        ["Tip_Border"] = (
            "Draws a rectangular frame around the whole image. The number is the thickness of the frame in pixels. 0 turns it off.",
            "Resmin tamamının çevresine dikdörtgen bir çerçeve çizer. Sayı, çerçevenin piksel kalınlığıdır. 0 kapatır."),
        ["Tip_OutlineAdvanced"] = (
            "Draws a line around the outside of every shape instead of the shape itself. The number is the thickness in pixels. 0 turns it off.\n\nTogether with Inner Outline you get a line on both sides of the edge.",
            "Şeklin kendisi yerine, her şeklin dışını saran bir çizgi çizer. Sayı piksel kalınlığıdır. 0 kapatır.\n\nİçten Kontur ile birlikte kullanırsan kenarın iki yanında da çizgi olur."),
        ["Tip_InlineAdvanced"] = (
            "Draws a line along the inside edge of every shape and leaves its middle empty. The number is the thickness in pixels. 0 turns it off.\n\nLike Outline, but you can choose the thickness.",
            "Her şeklin iç kenarı boyunca bir çizgi çizer, ortasını boş bırakır. Sayı piksel kalınlığıdır. 0 kapatır.\n\nDış Hat gibidir, ama kalınlığını sen seçersin."),
        ["Tip_InlineBorder"] = (
            "Draws a frame along the edges of the image, but only where the image itself is dark. It closes shapes that are cut off by the edge of the image. The number is the thickness in pixels. 0 turns it off.",
            "Resmin kenarları boyunca bir çerçeve çizer, ama yalnızca resmin kendisinin koyu olduğu yerlerde. Resmin kenarında kesilen şekilleri kapatır. Sayı piksel kalınlığıdır. 0 kapatır."),
        ["Tip_Erosion"] = (
            "Makes all shapes thinner by removing this many pixels from their edges. Good for removing small dots and dirt, which also makes drawing much faster. Thin lines disappear completely if the value is too high. 0 turns it off.",
            "Tüm şekillerin kenarından bu kadar piksel silerek onları inceltir. Küçük noktaları ve kirleri temizlemek için iyidir, bu da çizimi çok hızlandırır. Değer fazla yüksekse ince çizgiler tamamen kaybolur. 0 kapatır."),
        ["Tip_UnlockAspect"] = (
            "Lets you change the width and the height separately, so the image can be stretched. When off, the other side follows so that the image keeps its proportions.",
            "Genişliği ve yüksekliği ayrı ayrı değiştirmeni sağlar, resim esnetilebilir. Kapalıyken öbür kenar da değişir ve resmin oranı korunur."),
        ["Tip_RefreshConfigs"] = (
            "Reloads the list of config files from the selected folder.",
            "Seçili klasördeki kayıt dosyalarının listesini yeniler."),
        ["Tip_SelectFolder"] = (
            "Chooses the folder that contains your config files. All .drawcfg files in it are listed below.",
            "Kayıt dosyalarının bulunduğu klasörü seçer. İçindeki tüm .drawcfg dosyaları aşağıda listelenir."),
        ["Tip_SaveConfig"] = (
            "Saves everything you have set to a file, so that you can load it again later:\n\n- General: interval, click delay, thresholds, drawing method and Free Draw mode\n- Filters: all of them\n- Advanced: colours, positions, brush and bucket\n- Automation: the whole action list, including any text you typed there. Do not put passwords in it if you share the file.\n\nThe image and its size are not saved.",
            "Yaptığın bütün ayarları bir dosyaya kaydeder, sonra yeniden yükleyebilirsin:\n\n- Genel: piksel aralığı, tık gecikmesi, eşikler, çizim yöntemi ve Free Draw modu\n- Filtreler: hepsi\n- Gelişmiş: renkler, yerleri, fırça ve kova\n- Otomasyon: eylem listesinin tamamı, oraya yazdığın yazılar dâhil. Dosyayı paylaşacaksan içine şifre yazma.\n\nResim ve boyutu kaydedilmez."),
        ["Tip_OpenConfig"] = (
            "Opens a config file from anywhere on your computer and applies it immediately.",
            "Bilgisayarının herhangi bir yerindeki kayıt dosyasını açar ve hemen uygular."),
        ["Tip_LoadConfig"] = (
            "Applies the config that is selected in the list below. It replaces your current settings, filters and action list. Configs from older versions only change the numbers and Free Draw mode.\n\nPress \"Process Image\" afterwards, so that the filters are applied to your image.",
            "Aşağıdaki listede seçili olan kaydı uygular. Şu anki ayarlarının, filtrelerinin ve eylem listenin yerine geçer. Eski sürümlerin kayıtları yalnızca sayıları ve Free Draw modunu değiştirir.\n\nFiltrelerin resmine uygulanması için ardından \"Resmi İşle\"ye bas."),
        ["Tip_Automation"] = (
            "Actions run once, from top to bottom, right before the drawing starts. Use them to prepare the target app, for example: click the brush, click the colour box, write the colour code.\n\nClick an action to change or delete it.",
            "Eylemler, çizim başlamadan hemen önce yukarıdan aşağıya bir kez çalışır. Çizim yapacağın programı hazırlamak için kullan. Örneğin: fırçaya tıkla, renk kutusuna tıkla, renk kodunu yaz.\n\nBir eylemi değiştirmek ya da silmek için üzerine tıkla."),
        ["Tip_OpenButton"] = (
            "Opens an image from your computer. You can also drag a file into the window, or paste an image or its web address with Ctrl+V.",
            "Bilgisayarından bir resim açar. Dosyayı pencereye sürükleyebilir resmi ya da internet adresini Ctrl+V ile yapıştırabilirsin."),
        ["Tip_ProcessButton"] = (
            "Step 1. Turns the image into black and white using the values of the General and Filters tabs, and shows what will be drawn.\n\nPress it again whenever you change a threshold or a filter.",
            "1. adım. Genel ve Filtreler sekmelerindeki değerlere göre resmi siyah-beyaza çevirir ve neyin çizileceğini gösterir.\n\nBir eşiği ya da filtreyi değiştirdiğinde tekrar bas."),
        ["ContinueDraw"] = ("Continue", "Devam Et"),
        ["Tip_ContinueButton"] = (
            "Continues the drawing that you stopped at {0}%, instead of starting over.\n\nThe image appears where it was drawn. If the canvas has moved, drag the image exactly onto the finished part, then press {1}. The last few pixels are drawn again so that no gap is left.\n\nIf the canvas has not moved, you can simply press {2} instead: the drawing continues at once in the same place.\n\nYou can change the interval and the click delay before continuing. Changes to the image, filters or drawing method only apply to a new drawing. The list in the Automation tab runs again first. \"Begin Drawing\" starts over and replaces the stopped drawing. It is kept when AutoDraw is closed.",
            "%{0} tamamlanmışken durdurduğun çizimi baştan başlamadan sürdürür.\n\nResim, çizildiği yerde görünür. Tuval kaydıysa resmi çizilmiş kısmın tam üzerine sürükle, sonra {1} tuşuna bas. Boşluk kalmasın diye son birkaç piksel yeniden çizilir.\n\nTuval yerinden oynamadıysa bunun yerine {2} tuşuna basman yeterli: çizim aynı yerde hemen sürer.\n\nDevam etmeden önce piksel aralığını ve tık gecikmesini değiştirebilirsin. Resim, filtre ve çizim yöntemi değişiklikleri yalnızca yeni çizimde geçerli olur. Otomasyon sekmesindeki liste önce yeniden çalışır. \"Çizime Başla\" baştan başlar ve durdurulan çizimin yerini alır. AutoDraw kapansa da bu çizim saklanır."),
        ["Tip_RunButton"] = (
            "Step 2. Shows the image on top of your screen. Drag it to where it should be drawn, then use the keys:\n\n{0}: start drawing\n{1}: stop or cancel\n{2}: pause and continue\n\nWhile drawing, AutoDraw controls your mouse. If you move it yourself, the drawing pauses. You can change the keys in the settings.",
            "2. adım. Resmi ekranının üzerinde gösterir. Çizilmesini istediğin yere sürükle, sonra tuşları kullan:\n\n{0}: çizimi başlat\n{1}: durdur veya vazgeç\n{2}: duraklat ve devam et\n\nÇizim sırasında fareni AutoDraw yönetir. Sen oynatırsan çizim duraklar. Tuşları ayarlardan değiştirebilirsin."),

        // Actions
        ["ActionLeftClick"] = ("Left Click", "Sol Tık"),
        ["ActionRightClick"] = ("Right Click", "Sağ Tık"),
        ["ActionMoveTo"] = ("Move To", "Fareyi Götür"),
        ["ActionWriteString"] = ("Write Text", "Yazı Yaz"),
        ["ActionKeyDown"] = ("Key Down", "Tuşa Bas"),
        ["ActionKeyUp"] = ("Key Up", "Tuşu Bırak"),
        ["ActionWindowAdd"] = ("Add Action", "Eylem Ekle"),
        ["ActionWindowEdit"] = ("Edit Action", "Eylemi Düzenle"),
        ["ActionPick"] = ("Pick", "Seç"),
        ["ActionSpeed"] = ("Speed (pixels/s):", "Hız (piksel/sn):"),
        ["ActionDelay"] = ("Delay (ms):", "Bekleme (ms):"),
        ["ActionAwaitClick"] = ("Click a point on the screen...", "Ekranda bir noktaya tıkla..."),
        ["ActionAwaitKey"] = ("Press a key...", "Bir tuşa bas..."),
        ["ActionNeedsPosition"] = ("Press Pick and click a point.", "Seç'e bas ve bir noktaya tıkla."),
        ["ActionNeedsKey"] = ("Press Pick and press a key.", "Seç'e bas ve bir tuşa bas."),
        ["ActionNeedsText"] = ("Write a text first.", "Önce bir yazı yaz."),
        ["Confirm"] = ("Confirm", "Tamam"),
        ["Cancel"] = ("Cancel", "Vazgeç"),
        ["Delete"] = ("Delete", "Sil"),
        ["Tip_ActionType"] = (
            "What should happen:\n\nLeft / Right Click: moves to a point and clicks.\nMove To: only moves the mouse.\nWrite Text: types the text.\nKey Down / Key Up: presses or releases a key. For a normal key press add both, first Key Down, then Key Up.",
            "Ne yapılacağı:\n\nSol / Sağ Tık: bir noktaya gidip tıklar.\nFareyi Götür: yalnızca fareyi taşır.\nYazı Yaz: yazıyı klavyeden yazar.\nTuşa Bas / Tuşu Bırak: bir tuşu basılı tutar ya da bırakır. Normal bir tuş vuruşu için ikisini de ekle: önce Tuşa Bas, sonra Tuşu Bırak."),
        ["Tip_ActionPick"] = (
            "Press this, then click the point on the screen (or press the key) that this action should use. That click or key press also reaches the app you click on.",
            "Buna bas, sonra ekranda bu eylemin kullanacağı noktaya tıkla (ya da tuşa bas). Bu tıklama veya tuş, tıkladığın programa da gider."),
        ["Tip_ActionText"] = (
            "The text that will be typed.\n\n{colorHex} is replaced with the average colour of the parts that will be drawn, for example 1E90FF. Use it to fill in the colour box of your drawing app.",
            "Yazılacak metin.\n\n{colorHex} yazarsan yerine, çizilecek kısımların ortalama renk kodu gelir, örneğin 1E90FF. Çizim programının renk kutusunu doldurmak için kullan."),
        ["Tip_ActionSpeed"] = (
            "How fast the mouse moves to the point, in pixels per second. 0 moves it instantly. Some games ignore clicks when the mouse jumps; try 1000 there. Has no effect on text and keys.",
            "Farenin noktaya ne hızla gideceği (saniyede piksel). 0 yazarsan anında gider. Bazı oyunlar fare zıplayınca tıklamayı algılamaz; orada 1000 dene. Yazı ve tuşlarda etkisi yoktur."),
        ["Tip_ActionDelay"] = (
            "How long to wait after this action, in milliseconds (1000 = 1 second). Raise it if the target app needs time, for example to open a menu.",
            "Bu eylemden sonra ne kadar bekleneceği (1000 = 1 saniye). Karşıdaki programın zamana ihtiyacı varsa, örneğin bir menü açılıyorsa yükselt."),

        // Preview
        ["PreviewLocked"] = ("locked", "kilitli"),
        ["Tip_PreviewSize"] = (
            "Size as a percentage of the original image, up to 500. The mouse wheel over the image does the same, and the plus and minus keys change it by 1.\n\nA width or height that you locked in the main window stays as it is.",
            "Özgün resmin yüzdesi olarak boyut, en çok 500. Resmin üzerinde fare tekerleği de aynı işi yapar, artı ve eksi tuşları 1 değiştirir.\n\nAna pencerede kilitlediğin genişlik ya da yükseklik değişmez."),
        ["PreviewXLock"] = ("X Lock:", "X Kilidi:"),
        ["PreviewYLock"] = ("Y Lock:", "Y Kilidi:"),
        ["Tip_Preview"] = (
            "Drag the image to where it should be drawn. The arrow keys move it by one pixel.\n\nTurn the mouse wheel to change the size. The top left corner shows the size and the time.\n\n{0}: start drawing\n{1} or Escape: cancel\n{2}: lock or unlock the position and the size\n\nThe small arrow at the top left opens the exact position and size.",
            "Resmi, çizilmesini istediğin yere sürükle. Ok tuşları resmi bir piksel oynatır.\n\nBoyutu fare tekerleğiyle değiştir. Boyut ve süre sol üst köşede yazar.\n\n{0}: çizimi başlat\n{1} ya da Escape: vazgeç\n{2}: konumu ve boyutu kilitle veya kilidini aç\n\nSol üstteki küçük ok, tam konum ve boyut ayarını açar."),
        ["Tip_PreviewLock"] = (
            "Keeps this coordinate fixed while you drag the image, so that it only moves in the other direction.",
            "Resmi sürüklerken bu koordinatı sabit tutar, resim yalnızca öbür yönde hareket eder."),
        ["Tip_PreviewPosition"] = (
            "Exact screen position of the top left corner of the drawing, in pixels. Screens to the left of or above your main screen have negative values.",
            "Çizimin sol üst köşesinin ekrandaki tam konumu (piksel). Ana ekranının solundaki ya da üstündeki ekranlarda değerler eksi olur."),

        // Drawing
        ["StatusPlanning"] = ("Planning the strokes...", "Çizgiler planlanıyor..."),
        ["StatusDrawing"] = ("Pixels: {0}/{1}\nPiece: {2}/{3}\nTime left: {4}", "Piksel: {0}/{1}\nParça: {2}/{3}\nKalan süre: {4}"),
        ["DrawingFinishedTitle"] = ("Drawing finished!", "Çizim bitti!"),
        ["DrawingFinished"] = ("Your image has been drawn.", "Resmin çizildi."),

        // Messages
        ["MessageWindow"] = ("Message", "Mesaj"),
        ["Error"] = ("Error!", "Hata!"),
        ["ErrorUnexpected"] = ("An unexpected error occurred", "Beklenmeyen bir hata oluştu"),
        ["ErrorNoImage"] = ("Please open an image first.", "Lütfen önce bir resim aç."),
        ["ErrorNotProcessed"] = ("Please press \"Process Image\" first.", "Lütfen önce \"Resmi İşle\" düğmesine bas."),
        ["ErrorNothingToDraw"] = (
            "There is nothing to draw: the processed image is completely white. Raise the maximum luminance threshold, or turn on Invert, then process the image again.",
            "Çizilecek bir şey yok: işlenmiş resim tamamen beyaz. Parlaklık eşiğinin en çok değerini yükselt ya da Ters Çevir'i aç, sonra resmi yeniden işle."),
        ["ErrorBadImage"] = ("This file could not be opened as an image.", "Bu dosya resim olarak açılamadı."),
        ["ErrorPaste"] = ("There is no image on the clipboard.", "Panoda bir resim yok."),
        ["ErrorConfig"] = ("This config could not be loaded:\n{0}", "Bu kayıt yüklenemedi:\n{0}"),
        ["ErrorFolder"] = ("Please provide a valid location!", "Lütfen geçerli bir konum gir!"),
        ["ErrorFolderNotEmpty"] = ("Please choose an empty folder.", "Lütfen boş bir klasör seç."),
        ["ErrorCacheProtected"] = (
            "The folder appears to be protected. The cache could not be cleared.",
            "Klasör korumalı görünüyor. Önbellek temizlenemedi."),
        ["ErrorTheme"] = ("The theme could not be loaded:\n{0}", "Tema yüklenemedi:\n{0}"),

        // File dialogs
        ["DialogOpenImage"] = ("Open Image", "Resim Aç"),
        ["DialogSaveImage"] = ("Save Processed Image", "İşlenmiş Resmi Kaydet"),
        ["DialogSaveConfig"] = ("Save Config", "Kaydı Kaydet"),
        ["DialogOpenConfig"] = ("Load Config", "Kayıt Yükle"),
        ["DialogOpenTheme"] = ("Open Theme", "Tema Aç"),
        ["DialogSaveTheme"] = ("Save Theme", "Temayı Kaydet"),

        // Settings
        ["SettingsTitle"] = ("Settings", "Ayarlar"),
        ["SettingsGeneral"] = ("General", "Genel"),
        ["SettingsDrawing"] = ("Drawing", "Çizim"),
        ["SettingsDebugging"] = ("Debugging", "Sorun Giderme"),
        ["SettingsThemes"] = ("Themes and Configs", "Temalar ve Klasörler"),
        ["SettingsMarketplace"] = ("Marketplace", "Tema Mağazası"),
        ["SettingsThemeEditor"] = ("Theme Editor", "Tema Düzenleyici"),
        ["SettingsFolders"] = ("Folders", "Klasörler"),
        ["SettingsAI"] = ("AI Generation", "Yapay Zekâ"),
        ["SettingsInfo"] = ("Info", "Bilgi"),
        ["SettingsAbout"] = ("About", "Hakkında"),
        ["SettingsLicenses"] = ("Licenses", "Lisanslar"),
        ["InfoVersion"] = ("Version: {0}", "Sürüm: {0}"),
        ["InfoRuntime"] = ("Runs on: {0}", "Çalışma ortamı: {0}"),
        ["HeaderGeneric"] = ("Generic:", "Genel:"),
        ["HeaderKeybinds"] = ("Shortcut keys:", "Kısayol tuşları:"),
        ["ShowPopup"] = ("Show a message when the drawing is finished", "Çizim bitince mesaj göster"),
        ["NoRescan"] = ("No backtracking (may trigger auto-clicker detection)", "Geri dönüşleri kapat (oto-tıklama korumasını tetikleyebilir)"),
        ["KeyStart"] = ("Begin drawing:", "Çizimi başlat:"),
        ["KeyStop"] = ("Stop drawing:", "Çizimi durdur:"),
        ["KeyLock"] = ("Lock preview:", "Önizlemeyi kilitle:"),
        ["KeyPause"] = ("Pause drawing:", "Çizimi duraklat:"),
        ["KeySkip"] = ("Skip backtracking:", "Geri dönüşü atla:"),
        ["KeyContinue"] = ("Continue drawing:", "Kaldığı yerden devam:"),
        ["KeyWaiting"] = ("Press a key...", "Bir tuşa bas..."),
        ["AltMouse"] = ("Use the alternative mouse control (only if necessary)", "Alternatif fare kontrolünü kullan (yalnızca gerekirse)"),
        ["LogFile"] = ("Write a log file", "Günlük dosyası tut"),
        ["ThemesInstalled"] = ("Installed Themes", "Yüklü Temalar"),
        ["ThemesOnline"] = ("Marketplace Themes", "Mağazadaki Temalar"),
        ["ThemeLoad"] = ("Load", "Kullan"),
        ["ThemeInstall"] = ("Install", "Yükle"),
        ["ThemeInstalled"] = ("\"{0}\" is installed. You can use it from Installed Themes.", "\"{0}\" yüklendi. Yüklü Temalar sekmesinden kullanabilirsin."),
        ["ThemeInstalledTitle"] = ("Theme installed", "Tema yüklendi"),
        ["ThemeBy"] = ("Theme by {0}", "Hazırlayan: {0}"),
        ["ThemeLocal"] = ("Stored on this computer", "Bu bilgisayarda kayıtlı"),
        ["PleaseWait"] = ("Please wait...", "Lütfen bekle..."),
        ["MarketplaceFailed"] = ("The marketplace could not be reached.", "Tema mağazasına ulaşılamadı."),
        ["DarkLight"] = ("Dark/Light", "Koyu/Açık"),
        ["FileNew"] = ("New", "Yeni"),
        ["FileOpen"] = ("Open", "Aç"),
        ["FileSave"] = ("Save", "Kaydet"),
        ["FileClear"] = ("Clear cache", "Önbelleği temizle"),
        ["ThemeApply"] = ("Apply Theme", "Temayı Uygula"),
        ["ThemesFolder"] = ("Themes folder:", "Temalar klasörü:"),
        ["CacheFolder"] = ("Folder for cached theme pictures:", "Tema resimlerinin önbellek klasörü:"),
        ["Reveal"] = ("Show/Hide", "Göster/Gizle"),
        ["SaveKey"] = ("Save OpenAI Key", "OpenAI Anahtarını Kaydet"),
        ["KeySaved"] = ("The key is saved.", "Anahtar kaydedildi."),

        // Settings explanations
        ["Tip_ShowPopup"] = (
            "Shows a small message window when a drawing is complete. No message is shown when you stop the drawing yourself.",
            "Çizim tamamlanınca küçük bir mesaj penceresi gösterir. Çizimi kendin durdurursan mesaj çıkmaz."),
        ["Tip_NoRescan"] = (
            "Only affects the DFS method. Normally the button stays pressed and the mouse travels back over finished parts to reach the next one. When this is on, the button is released and the mouse jumps there directly.\n\nThis is often faster, but it causes many quick clicks. Some games think that this is an auto-clicker.",
            "Yalnızca DFS yöntemini etkiler. Normalde tuş basılı kalır ve fare, sıradaki yere ulaşmak için çizilmiş yerlerin üzerinden geri döner. Bu açıkken tuş bırakılır ve fare doğrudan oraya atlar.\n\nÇoğu zaman daha hızlıdır, ama art arda çok sayıda hızlı tıklama oluşur. Bazı oyunlar bunu oto-tıklayıcı sanabilir."),
        ["Tip_KeyStart"] = (
            "Starts the drawing while the image preview is on the screen. Click, then press the new key.",
            "Resim önizlemesi ekrandayken çizimi başlatır. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_KeyStop"] = (
            "Stops the drawing immediately and gives you back your mouse. You can continue later with the \"Continue\" button in the main window. While the preview is on the screen, it cancels the preview. Click, then press the new key.",
            "Çizimi hemen durdurur ve fareyi sana bırakır. Sonra ana penceredeki \"Devam Et\" düğmesiyle sürdürebilirsin. Önizleme ekrandaysa onu kapatır. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_KeyLock"] = (
            "Locks the preview where it is, so that you cannot drag it by accident. Press the key again to unlock. Click, then press the new key.",
            "Önizlemeyi bulunduğu yerde kilitler, böylece yanlışlıkla sürükleyemezsin. Kilidi açmak için tuşa tekrar bas. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_KeyPause"] = (
            "Pauses the drawing and releases the mouse button. Press it again to continue from the same place; do not move the window you are drawing on. Click, then press the new key.",
            "Çizimi duraklatır ve fare tuşunu bırakır. Aynı yerden devam etmek için tekrar bas; bu arada çizim yaptığın pencereyi oynatma. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_KeySkip"] = (
            "As long as you hold this key, the mouse jumps over finished parts instead of travelling back over them. Not needed when \"No backtracking\" is on. Click, then press the new key.",
            "Bu tuşu basılı tuttuğun sürece fare, çizilmiş yerlerin üzerinden geri dönmek yerine onları atlar. \"Geri dönüşleri kapat\" seçeneği açıksa gerekmez. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_KeyContinue"] = (
            "Continues a paused or stopped drawing at once, from the pixel where it was stopped and in the same place on the screen. It works while another window is in front.\n\nDo not move or scroll the canvas in between. If it did move, use the \"Continue\" button in the main window, which lets you line the image up first. The key does nothing when there is no stopped drawing. Click, then press the new key.",
            "Duraklatılan ya da durdurulan çizimi, durduğu pikselden ve ekrandaki aynı yerde hemen sürdürür. Önde başka bir pencere varken de çalışır.\n\nBu arada tuvali oynatma veya kaydırma. Oynadıysa ana penceredeki \"Devam Et\" düğmesini kullan; önce resmi hizalamanı sağlar. Durdurulmuş çizim yoksa tuş bir şey yapmaz. Değiştirmek için tıkla, sonra yeni tuşa bas."),
        ["Tip_AltMouse"] = (
            "Moves the mouse in a different way. Try it only if the mouse does not move or does not click in a certain game. The normal method is more reliable elsewhere.",
            "Fareyi farklı bir yöntemle hareket ettirir. Yalnızca belirli bir oyunda fare hareket etmiyor ya da tıklamıyorsa dene. Diğer yerlerde normal yöntem daha güvenilirdir."),
        ["Tip_LogFile"] = (
            "Writes technical messages and errors to a text file, one file per day. Turn it on when you want to find out why something fails. The files are here:\n{0}",
            "Teknik mesajları ve hataları günlük bir metin dosyasına yazar. Bir şeyin neden çalışmadığını bulmak istediğinde aç. Dosyalar burada:\n{0}"),
        ["Tip_DarkLight"] = (
            "Switches between the two built-in themes. Also use this to get back to the normal look after a broken theme.",
            "İki hazır tema arasında geçiş yapar. Bozuk bir temadan sonra normal görünüme dönmek için de bunu kullan."),
        ["Tip_ThemeEditor"] = (
            "Themes are written in Avalonia XAML. \"New\" gives you a template with explanations, \"Apply Theme\" tries it out immediately. Save the theme to keep it after a restart. Errors appear in the lower box.",
            "Temalar Avalonia XAML ile yazılır. \"Yeni\" açıklamalı bir şablon verir, \"Temayı Uygula\" hemen dener. Temanın yeniden açılışta kalması için kaydet. Hatalar alttaki kutuda görünür."),
        ["Tip_ThemesFolder"] = (
            "The folder where installed themes are kept. Themes that are already installed are not moved when you change it.",
            "Yüklü temaların tutulduğu klasör. Değiştirdiğinde önceden yüklenmiş temalar taşınmaz."),
        ["Tip_CacheFolder"] = (
            "Pictures of marketplace themes are kept here, so that they do not have to be downloaded again. The folder must be empty when you choose it. The change takes effect after a restart.",
            "Mağazadaki temaların resimleri yeniden indirilmesin diye burada tutulur. Seçtiğin klasör boş olmalıdır. Değişiklik, program yeniden açılınca geçerli olur."),
        ["Tip_ClearCache"] = (
            "Deletes only the theme pictures that AutoDraw downloaded. Your own files and installed themes are not touched.",
            "Yalnızca AutoDraw'un indirdiği tema resimlerini siler. Kendi dosyalarına ve yüklü temalara dokunmaz."),
        ["Tip_OpenAiKey"] = (
            "Your personal key from OpenAI. It is stored unencrypted in the settings file on this computer, so do not share that file. Leave the box empty and save to delete the key.",
            "OpenAI'den aldığın kişisel anahtar. Bu bilgisayardaki ayar dosyasında şifrelenmeden saklanır, bu yüzden o dosyayı kimseyle paylaşma. Anahtarı silmek için kutuyu boş bırakıp kaydet."),

        // AI prompt
        ["AITitle"] = ("AI Generation", "Yapay Zekâ ile Resim Üret"),
        ["AIQualityLow"] = ("Low quality", "Düşük kalite"),
        ["AIQualityMedium"] = ("Medium quality", "Orta kalite"),
        ["AIQualityHigh"] = ("High quality", "Yüksek kalite"),
        ["AIGenerate"] = ("Generate", "Üret"),
        ["AIGenerating"] = ("Generating...", "Üretiliyor..."),
        ["AINoKeyMessage"] = ("OpenAI needs an API key. Enter it above, or choose a free service.", "OpenAI için API anahtarı gerekiyor. Yukarıya gir ya da ücretsiz bir hizmet seç."),
        ["AIFailed"] = ("The image could not be generated:\n{0}", "Resim üretilemedi:\n{0}"),
        ["Tip_AIPrompt"] = (
            "Describe the image you want. Words like \"line drawing\", \"thick lines\" and \"white background\" give images that are easy to draw.\n\nThese services understand English best. If the image looks like a photo, use \"Photo to line drawing\" in the Filters tab.",
            "İstediğin resmi İngilizce anlat. \"line drawing\" (çizgi resim), \"thick lines\" (kalın çizgiler) ve \"white background\" (beyaz arka plan) gibi ifadeler kolay çizilebilen resimler verir.\n\nBu hizmetler en iyi İngilizce anlar. Resim fotoğraf gibi gelirse Filtreler sekmesindeki \"Fotoğraftan çizgi resim\"i kullan."),
        ["Tip_AIQuality"] = (
            "Higher quality takes longer and costs more. Low is usually enough for a drawing.",
            "Yüksek kalite daha uzun sürer ve daha pahalıdır. Çizim için çoğunlukla düşük kalite yeterlidir."),
        ["Tip_AIGenerate"] = (
            "Sends your description to the chosen service and opens the result in AutoDraw. If you extend an image, the image is sent too.",
            "Açıklamanı seçtiğin hizmete gönderir ve sonucu AutoDraw'da açar. Resim genişletirken resmin de gönderilir."),

        // Developer tools
        ["DevTitle"] = ("Developer Tools", "Geliştirici Araçları"),
        ["DevPopup"] = ("Test message", "Mesajı dene"),
        ["DevPopupText"] = ("This is what a message looks like.", "Mesajlar böyle görünür."),
        ["DevBenchmark"] = ("Measure speed", "Hızı ölç"),
        ["DevResults"] = ("Processing times:", "İşleme süreleri:"),
        ["Tip_DevBenchmark"] = (
            "Processes empty images of four sizes and shows how many milliseconds each one takes.",
            "Dört farklı boyutta boş resim işler ve her birinin kaç milisaniye sürdüğünü gösterir."),

        // Tools, estimate and Advanced tab
        ["MainTabAdvanced"] = ("Advanced", "Gelişmiş"),
        ["AlgorithmOutlinesFirst"] = ("Outlines First", "Önce Ana Hatlar"),
        ["StatusPaused"] = ("{0}\n{1}: continue\n{2}: stop", "{0}\n{1}: devam et\n{2}: durdur"),
        ["PausedByMouse"] = ("Paused: you moved the mouse", "Duraklatıldı: fareyi oynattın"),
        ["PausedByWindow"] = ("Paused: another window is in front", "Duraklatıldı: öne başka pencere geldi"),
        ["PausedByKey"] = ("Paused", "Duraklatıldı"),
        ["Seconds"] = ("{0} s", "{0} sn"),
        ["MinutesSeconds"] = ("{0} min {1} s", "{0} dk {1} sn"),
        ["HoursMinutes"] = ("{0} h {1} min", "{0} sa {1} dk"),
        ["Estimate"] = ("About {0}, {1} pieces", "Yaklaşık {0}, {1} parça"),
        ["EstimateWorking"] = ("Calculating the time...", "Süre hesaplanıyor..."),
        ["BrushSize"] = ("Size: {0}", "Boyut: {0}"),
        ["SpeckSize"] = ("Up to {0} px", "En çok {0} px"),
        ["EraseSpecks"] = ("Erase specks", "Noktaları sil"),
        ["CropApply"] = ("Crop", "Kırp"),
        ["ResetSettings"] = ("Default settings", "Varsayılan ayarlara dön"),
        ["Tip_ResetSettings"] = (
            "Puts the General and Filters tabs back to how they were after the installation. Colours, places on the screen, the automation list and your saved files stay.\n\nThe same happens every time AutoDraw starts. To keep your settings, save them as a config in this tab.",
            "Genel ve Filtreler sekmelerini ilk kurulumdaki hâline getirir. Renkler, ekrandaki yerler, otomasyon listesi ve kayıt dosyaların kalır.\n\nAutoDraw her açıldığında da bu ayarlarla başlar. Kendi ayarlarını saklamak için bu sekmeden kaydet."),
        ["Tip_ToolFlip"] = ("Turns the image upside down like a reflection in water.", "Resmi sudaki yansıma gibi baş aşağı çevirir."),
        ["RotateDone"] = ("Done", "Tamam"),
        ["CropCancel"] = ("Cancel", "Vazgeç"),
        ["AdvancedEnable"] = ("Turn on advanced settings", "Gelişmiş ayarları aç"),
        ["Experimental"] = ("BETA", "DENEYSEL"),
        ["AdvancedColors"] = ("Drawing in colour", "Renkli çizim"),
        ["UseColors"] = ("Draw with the colours below", "Aşağıdaki renklerle çiz"),
        ["AddColors"] = ("Pick from screen", "Ekrandan seç"),
        ["PickDone"] = ("Finish picking", "Seçimi bitir"),
        ["AddManual"] = ("Add by code", "Kodla ekle"),
        ["ClearPalette"] = ("Clear", "Temizle"),
        ["SkipBackground"] = ("Skip the background colour", "Zemin rengini atla"),
        ["BackgroundColor"] = ("Background:", "Zemin rengi:"),
        ["PickScreen"] = ("Pick", "Seç"),
        ["ToolDelay"] = ("Wait after selecting (ms):", "Seçimden sonra bekle (ms):"),
        ["AdvancedBrush"] = ("Brush", "Fırça"),
        ["GameBrushSize"] = ("Brush size in the game (px):", "Oyundaki fırça kalınlığı (px):"),
        ["AdvancedBucket"] = ("Paint bucket", "Boya kovası"),
        ["UseBucket"] = ("Fill large areas with the bucket", "Geniş alanları kovayla doldur"),
        ["BrushButton"] = ("Brush button:", "Fırça düğmesi:"),
        ["BucketButton"] = ("Bucket button:", "Kova düğmesi:"),
        ["FillArea"] = ("Smallest area to fill (px):", "Doldurulacak en küçük alan (px):"),
        ["NoPosition"] = ("not picked", "seçilmedi"),
        ["PickColorsHint"] = (
            "Click every colour in the game, one after another.\nPress Escape when you are done.",
            "Oyundaki renklere sırayla tıkla.\nBitince Escape'e bas."),
        ["PickPositionHint"] = ("Click the place of this colour in the game.\nEscape: cancel", "Oyunda bu rengin yerine tıkla.\nEscape: vazgeç"),
        ["PickBackgroundHint"] = ("Click an empty part of the canvas.\nEscape: cancel", "Tuvalin boş bir yerine tıkla.\nEscape: vazgeç"),
        ["PickBrushHint"] = ("Click the brush button in the game.\nEscape: cancel", "Oyundaki fırça düğmesine tıkla.\nEscape: vazgeç"),
        ["PickBucketHint"] = ("Click the paint bucket button in the game.\nEscape: cancel", "Oyundaki boya kovası düğmesine tıkla.\nEscape: vazgeç"),
        ["ErrorNoPalette"] = (
            "The palette in the Advanced tab is empty. Add at least one colour, or switch off \"Draw with the colours below\".",
            "Gelişmiş sekmesindeki palet boş. En az bir renk ekle ya da \"Aşağıdaki renklerle çiz\" seçeneğini kapat."),
        ["ErrorColorPosition"] = (
            "AutoDraw does not know where these colours are in the game:\n{0}\n\nClick \"not picked\" next to each one in the Advanced tab.",
            "Şu renklerin oyundaki yeri bilinmiyor:\n{0}\n\nGelişmiş sekmesinde her birinin yanındaki \"seçilmedi\" düğmesine tıkla."),
        ["ErrorBucketPosition"] = (
            "The paint bucket needs two places: the brush button and the bucket button of the game. Pick both in the Advanced tab, or switch the bucket off.",
            "Boya kovası için oyundaki fırça ve kova düğmelerinin yeri gerekiyor. İkisini de Gelişmiş sekmesinde seç ya da kovayı kapat."),
        ["PauseOnMouseMove"] = ("Pause when I move the mouse", "Fareyi oynatınca duraklat"),
        ["PauseOnWindowChange"] = ("Pause when another window comes to the front", "Öne başka pencere gelince duraklat"),
        ["Tip_PauseOnMouseMove"] = (
            "Pauses the drawing as soon as you move your mouse, and releases the button. This keeps a careless movement from ruining the picture. A short bump does nothing.\n\nPress the \"Continue drawing\" key to go on from the same pixel. Turn this off if drawing pauses by itself, for example with a drawing tablet.",
            "Fareni oynattığın anda çizimi duraklatır ve tuşu bırakır. Böylece istemeden yaptığın bir hareket resmi bozmaz. Kısa bir sarsıntı etkilemez.\n\nAynı pikselden sürdürmek için \"Kaldığı yerden devam\" tuşuna bas. Çizim kendiliğinden duraklıyorsa, örneğin çizim tableti kullanıyorsan, bunu kapat."),
        ["Tip_PauseOnWindowChange"] = (
            "Pauses when the window that is drawn on loses the focus, for example because of a message or Alt+Tab. Otherwise AutoDraw would click around in the other window.\n\nThe \"Continue drawing\" key brings the right window back and goes on. With Alt+Tab, letting go of Left Alt also stops the drawing if that is your stop key. The same key continues it.",
            "Çizim yapılan pencere arkada kalınca, örneğin bir ileti ya da Alt+Tab yüzünden, çizimi duraklatır. Yoksa AutoDraw öndeki pencerede rastgele tıklardı.\n\n\"Kaldığı yerden devam\" tuşu doğru pencereyi öne getirip çizimi sürdürür. Durdurma tuşun Sol Alt ise Alt+Tab'da tuşu bırakınca çizim durur; aynı tuş onu da devam ettirir."),
        ["Tip_AlgorithmOutlinesFirst"] = (
            "Draws the edges of all shapes first and fills them afterwards. The picture can be recognised early, which helps when time runs out before the drawing is finished.\n\nIt takes a little longer than DFS, because every shape is drawn in two parts.",
            "Önce bütün şekillerin kenarlarını çizer, içlerini sonra doldurur. Resim erkenden tanınır; süre çizim bitmeden dolarsa işe yarar.\n\nHer şekil iki parçada çizildiği için DFS'den biraz uzun sürer."),
        ["Tip_Estimate"] = (
            "How long the drawing will take with the current settings, including the waits in the Automation tab. AutoDraw measures the speed of the mouse while it draws, so the time gets more exact after the first drawing.\n\nMany pieces are slow because of the click delay. Erase specks, lower the click delay or make the image smaller to save time.",
            "Çizimin şu anki ayarlarla ne kadar süreceği. Otomasyon sekmesindeki beklemeler de dâhildir. AutoDraw çizerken farenin hızını ölçer, bu yüzden ilk çizimden sonra süre daha doğru olur.\n\nParça sayısı çoksa tık gecikmesi yüzünden yavaşlar. Süreyi kısaltmak için küçük noktaları sil, tık gecikmesini düşür ya da resmi küçült."),
        ["Tip_ToolMove"] = (
            "Move and zoom. Drag to move the image and use the mouse wheel to zoom.\n\nWith the other tools, you can still move the image with the middle mouse button.",
            "Taşı ve yakınlaştır. Resmi sürükleyerek taşı, tekerlekle yakınlaştır.\n\nDiğer araçlar seçiliyken de resmi tekerleğe basılı tutarak taşıyabilirsin."),
        ["Tip_ToolEraser"] = (
            "Eraser. Hold the left button and drag over the parts that should not be drawn. Zoom in for fine work and set the size below or with Ctrl and the mouse wheel. Shift+click erases a straight line from the last point.\n\nYour changes stay when you press \"Process Image\" again.",
            "Silgi. Çizilmesini istemediğin yerlerin üzerinden sol tuş basılıyken geç. İnce iş için yakınlaştır, boyutu aşağıdan ya da Ctrl ve fare tekerleğiyle ayarla. Shift+tık, son noktadan buraya düz bir çizgi siler.\n\n\"Resmi İşle\"ye yeniden bassan da değişikliklerin kalır."),
        ["Tip_ToolPencil"] = (
            "Pencil. Adds parts by hand, for example to close a gap in a line. It draws in black. Shift+click draws a straight line from the last point.\n\nWith a palette from the Advanced tab, it uses the colour whose square you clicked there.",
            "Kalem. Elle ekleme yapar, örneğin bir çizgideki boşluğu kapatır. Siyah çizer. Shift+tık, son noktadan buraya düz bir çizgi çeker.\n\nGelişmiş sekmesindeki palet kullanılıyorsa orada karesine tıkladığın renkle çizer."),
        ["Tip_ToolPiece"] = (
            "Piece eraser. One click removes a whole connected piece, for example a dot that was left over. \"Erase specks\" removes all small pieces at once.\n\nPress \"Process Image\" first.",
            "Parça silgisi. Tek tıkla birbirine bağlı bir parçanın tamamını siler, örneğin arta kalan bir noktayı. \"Noktaları sil\" küçük parçaların hepsini birden siler.\n\nÖnce \"Resmi İşle\"ye bas."),
        ["Tip_ToolCrop"] = (
            "Crop. Drag a box around the part that you want to keep, then press \"Crop\".",
            "Kırpma. Kalmasını istediğin yeri kutu içine al, sonra \"Kırp\"a bas."),
        ["Tip_ToolRotateLeft"] = ("Rotates the image by 90 degrees to the left.", "Resmi 90 derece sola döndürür."),
        ["Tip_ToolRotateRight"] = ("Rotates the image by 90 degrees to the right.", "Resmi 90 derece sağa döndürür."),
        ["Tip_ToolRotate"] = (
            "Rotate by any angle. Drag the image with the mouse, move the slider or type the degrees.\n\nHold Shift while dragging to stop every 15 degrees.",
            "İstediğin açıda döndür. Resmi fareyle çevir, kaydırıcıyı oynat ya da dereceyi yaz.\n\nÇevirirken Shift'e basılı tutarsan 15 derecede bir durur."),
        ["Tip_Angle"] = (
            "Degrees from -180 to 180. Positive numbers turn to the right, negative ones to the left. You can type fractions such as 12.5.\n\nThe image gets a little larger so that no corner is cut off. The new corners are empty and are not drawn.",
            "-180 ile 180 arası derece. Artı sayılar sağa, eksi sayılar sola döndürür. 12,5 gibi küsurlu da yazabilirsin.\n\nKöşeler kesilmesin diye resim biraz büyür. Yeni köşeler boştur ve çizilmez."),
        ["Tip_RotateDone"] = ("Keeps this angle. You can undo it with Ctrl+Z.", "Bu açıyı bırakır. Ctrl+Z ile geri alabilirsin."),
        ["Tip_RotateCancel"] = ("Puts the image back the way it was before you rotated it.", "Resmi döndürmeden önceki hâline getirir."),
        ["Tip_ToolMirror"] = ("Mirrors the image, so that left and right are swapped.", "Resmi aynalar, sağ ile solu yer değiştirir."),
        ["Tip_ToolUndo"] = ("Undoes the last change (Ctrl+Z). Up to 50 steps are remembered.", "Son değişikliği geri alır (Ctrl+Z). En çok 50 adım hatırlanır."),
        ["Tip_ToolRedo"] = ("Repeats the change that you undid (Ctrl+Y).", "Geri aldığın değişikliği yineler (Ctrl+Y)."),
        ["Tip_ToolSize"] = (
            "Eraser and pencil: thickness in pixels of the image.\nPiece eraser: the largest piece that \"Erase specks\" removes, as a number of pixels.",
            "Silgi ve kalem: resmin pikseli olarak kalınlık.\nParça silgisi: \"Noktaları sil\"in sileceği en büyük parça, piksel sayısı olarak."),
        ["Tip_EraseSpecks"] = (
            "Removes every piece that has at most as many pixels as the slider shows. This also saves time, because each piece costs one click delay. If too much disappears, undo and choose a lower number.",
            "Kaydırıcıdaki sayı kadar ya da daha az pikselli bütün parçaları siler. Her parça bir tık gecikmesi harcadığı için çizim de kısalır. Fazlası silinirse geri al ve daha küçük bir sayı seç."),
        ["Tip_CropApply"] = ("Keeps only the part inside the box. You can undo this.", "Yalnızca kutunun içini bırakır. Geri alabilirsin."),
        ["Tip_Advanced"] = (
            "Drawing in colour, thick brushes and the paint bucket. These features are new and were not tried in every game, so test them with a small picture first.\n\nThis switch is off every time AutoDraw starts. While it is off, nothing in this tab is used, but your colours and positions are remembered.",
            "Renkli çizim, kalın fırça ve boya kovası. Bu özellikler yeni ve her oyunda denenmedi; önce küçük bir resimle dene.\n\nBu seçenek AutoDraw her açıldığında kapalıdır. Kapalıyken bu sekmedeki hiçbir ayar kullanılmaz, ama renklerin ve yerleri hatırlanır."),
        ["Tip_UseColors"] = (
            "Turns the image into the colours of the list. AutoDraw then selects each colour in the game by itself and draws the parts that belong to it, the largest areas first.\n\nThe filters and the luminance threshold are not used for this, only the alpha threshold. Turn it off to use the brush size or the bucket with a black and white picture.",
            "Resmi listedeki renklere çevirir. AutoDraw her rengi oyunda kendisi seçer ve o renge ait yerleri çizer; geniş alanlardan başlar.\n\nBunda filtreler ve parlaklık eşiği kullanılmaz, yalnızca saydamlık eşiği geçerlidir. Fırça kalınlığını ya da kovayı siyah beyaz resimde kullanmak için bunu kapat."),
        ["Tip_AddColors"] = (
            "Teaches AutoDraw the palette of the game. After pressing this, click every colour in the game once. The colour and its place on the screen are added to the list. Press Escape when you are done.\n\nDo not move the game window afterwards. If it moved, clear the list and pick the colours again.",
            "Oyunun paletini AutoDraw'a öğretir. Buna bastıktan sonra oyundaki her renge bir kez tıkla. Renk ve ekrandaki yeri listeye eklenir. Bitince Escape'e bas.\n\nSonrasında oyun penceresini oynatma. Oynadıysa listeyi temizleyip renkleri yeniden seç."),
        ["Tip_AddManual"] = (
            "Adds a colour that you type in yourself, for example FF0000 for red. Then click \"not picked\" to show where it is in the game.",
            "Kodunu kendin yazacağın bir renk ekler, örneğin kırmızı için FF0000. Sonra \"seçilmedi\"ye tıklayıp oyundaki yerini göster."),
        ["Tip_ClearPalette"] = ("Removes all colours from the list.", "Listedeki bütün renkleri siler."),
        ["Tip_PaletteSwatch"] = ("Click to use this colour for the pencil above the image.", "Resmin üstündeki kalemin bu rengi kullanması için tıkla."),
        ["Tip_PaletteHex"] = (
            "The code of the colour (RRGGBB). Correct it here if the game showed another shade while the mouse was over it.",
            "Rengin kodu (RRGGBB). Fare üzerindeyken oyun farklı bir ton gösterdiyse buradan düzelt."),
        ["Tip_PalettePosition"] = (
            "Where AutoDraw clicks to select this colour. Press it to pick another place.",
            "AutoDraw'ın bu rengi seçmek için tıkladığı yer. Başka bir yer seçmek için bas."),
        ["Tip_PaletteRemove"] = ("Removes this colour from the list.", "Bu rengi listeden siler."),
        ["Tip_SkipBackground"] = (
            "Leaves out everything that is closest to the background colour, because the canvas already has it. A white background then costs no time.\n\nTurn it off only if the canvas has another colour than the picture needs.",
            "Zemin rengine en yakın yerleri çizmez, çünkü tuval zaten o renktir. Böylece beyaz arka plan zaman harcamaz.\n\nYalnızca tuvalin rengi resme uymuyorsa kapat."),
        ["Tip_Background"] = (
            "The colour of the empty canvas, usually white (FFFFFF). Use \"Pick\" and click an empty part of the canvas.",
            "Boş tuvalin rengi, genelde beyazdır (FFFFFF). \"Seç\"e basıp tuvalin boş bir yerine tıkla."),
        ["Tip_ToolDelay"] = (
            "How long to wait after a colour or a tool was clicked, before drawing goes on. Raise it if parts are drawn in the colour before.",
            "Bir renge ya da araca tıkladıktan sonra çizime devam etmeden beklenecek süre. Bazı yerler önceki renkle çiziliyorsa yükselt."),
        ["Tip_BrushSize"] = (
            "The thickness of the brush that you selected in the game. With 1, every single pixel is passed over. With a thicker brush, the lines are further apart, so filled areas finish much faster.\n\nEnter the size as it looks on the screen. Too high a number leaves gaps, and details that are finer than the brush get lost.",
            "Oyunda seçtiğin fırçanın kalınlığı. 1 iken her pikselin üzerinden tek tek geçilir. Kalın fırçada çizgiler daha aralıklı olur, dolu alanlar çok daha çabuk biter.\n\nFırçanın ekranda göründüğü kalınlığı yaz. Sayı fazla büyükse boşluk kalır; fırçadan ince ayrıntılar da kaybolur."),
        ["Tip_UseBucket"] = (
            "Draws only the outline of large areas and fills the inside with one click of the paint bucket. This is much faster than drawing every line.\n\nThe game needs a paint bucket, and the canvas must be empty. If colour leaks out of a shape, undo in the game and use a thicker brush or a longer interval.",
            "Geniş alanların yalnızca kenarını çizer, içini boya kovasının tek tıkıyla doldurur. Her çizgiyi çizmekten çok daha hızlıdır.\n\nOyunda boya kovası olmalı ve tuval boş olmalı. Boya şeklin dışına taşarsa oyunda geri al, daha kalın fırça ya da daha yüksek piksel aralığı kullan."),
        ["Tip_PickBrush"] = (
            "Where the brush is selected in the game. AutoDraw goes back to it after using the bucket. Press \"Pick\", then click the brush in the game.",
            "Oyunda fırçanın seçildiği yer. AutoDraw kovayı kullandıktan sonra buna geri döner. \"Seç\"e bas, sonra oyundaki fırçaya tıkla."),
        ["Tip_PickBucket"] = (
            "Where the paint bucket is selected in the game. Press \"Pick\", then click the bucket in the game.",
            "Oyunda boya kovasının seçildiği yer. \"Seç\"e bas, sonra oyundaki kovaya tıkla."),
        ["Tip_FillArea"] = (
            "Areas with fewer pixels are drawn with the brush, because changing the tool takes longer than drawing them.",
            "Bundan az pikselli alanlar fırçayla çizilir, çünkü araç değiştirmek onları çizmekten uzun sürer."),

        // Text, canvas area, rehearsal, line drawing and more ways to choose colours
        ["AreaHint"] = (
            "Drag a box over the canvas of the game.   Escape or right click: cancel",
            "Oyundaki tuvalin üzerine bir kutu çiz.   Escape ya da sağ tık: vazgeç"),
        ["TextTitle"] = ("Text to image", "Yazıdan resim"),
        ["TextWatermark"] = ("Type your text here", "Yazını buraya yaz"),
        ["TextSize"] = ("Size:", "Boyut:"),
        ["TextBold"] = ("Bold", "Kalın"),
        ["TextCreate"] = ("Create", "Oluştur"),
        ["Tip_TextFont"] = (
            "The font of the text. Handwriting fonts are drawn with fewer strokes than thick ones.",
            "Yazı tipi. El yazısına benzeyen tipler kalın olanlardan daha az çizgiyle çizilir."),
        ["Tip_TextSize"] = ("Height of the letters in pixels, from 8 to 1000.", "Harflerin piksel olarak yüksekliği, 8 ile 1000 arası."),
        ["TimeLimit"] = ("Fit to a time", "Süreye sığdır"),
        ["TimeLimitSeconds"] = ("Seconds:", "Saniye:"),
        ["FitTime"] = ("Fit", "Sığdır"),
        ["Tip_TimeLimit"] = (
            "Makes the image smaller until it can be drawn in this time. Useful for games with a time limit. Choose a few seconds less than the game gives you.\n\nIf the image gets too small, erase specks, lower the click delay or use a thicker brush first.",
            "Resmi, bu sürede çizilebilecek boyuta kadar küçültür. Süre sınırı olan oyunlarda işe yarar. Oyunun verdiği süreden birkaç saniye az yaz.\n\nResim çok küçülüyorsa önce küçük noktaları sil, tık gecikmesini düşür ya da daha kalın fırça kullan."),
        ["StatusRepair"] = ("Looking for missed parts...", "Eksik yerler aranıyor..."),
        ["ErrorDownload"] = (
            "The image could not be loaded from this address. Save it on your computer and open the file instead.",
            "Resim bu adresten yüklenemedi. Resmi bilgisayarına kaydedip dosyayı aç."),
        ["ErrorTimeLimit"] = (
            "Even a very small version of this image takes longer than that. Choose more time, or lower the interval and the click delay.",
            "Bu resmin çok küçük hâli bile o süreye sığmıyor. Daha uzun bir süre yaz ya da piksel aralığını ve tık gecikmesini düşür."),
        ["ErrorHexBox"] = (
            "AutoDraw does not know where to type the colour code. Pick the code box in the Advanced tab, or switch off \"Type the colour code\".",
            "Renk kodunun nereye yazılacağı bilinmiyor. Gelişmiş sekmesinde kod kutusunu seç ya da \"Renk kodunu yaz\" seçeneğini kapat."),
        ["Tip_ToolText"] = ("Text. Turns typed text into an image that can be drawn.", "Yazı. Yazdığın metni çizilebilecek bir resme çevirir."),
        ["Tip_ToolArea"] = (
            "Fit to the canvas. Drag a box over the canvas of the game. The image gets as large as possible inside it, and the preview opens in the right place.\n\nWith \"Unlock Aspect Ratio\" in the Filters tab, the image is stretched to fill the box.",
            "Tuvale sığdır. Oyundaki tuvalin üzerine bir kutu çiz. Resim kutunun içine sığan en büyük boyuta gelir, önizleme de doğru yerde açılır.\n\nFiltreler sekmesinde en boy oranı serbestse resim kutuyu dolduracak şekilde esnetilir."),
        ["Tip_ToolPlay"] = (
            "Rehearsal. Shows here in a few seconds in which order the image will be drawn. Your mouse is not moved. Press it again to stop.\n\nPress \"Process Image\" first.",
            "Prova. Resmin hangi sırayla çizileceğini birkaç saniyede burada gösterir. Faren oynatılmaz. Durdurmak için yeniden bas.\n\nÖnce \"Resmi İşle\"ye bas."),
        ["HandDrawn"] = ("Hand-drawn look (0-100)", "Elle çizilmiş görünüm (0-100)"),
        ["Tip_HandDrawn"] = (
            "Bends the image, so that straight lines get crooked like in a drawing by hand. The preview shows the result.\n\n0: off\n25: slightly uneven\n50: clearly crooked\n100: strongly distorted\n\nIt only changes the picture. The mouse still moves as usual.",
            "Resmi yamultur, düz çizgiler elle çizilmiş gibi eğri büğrü olur. Sonucu önizlemede görürsün.\n\n0: kapalı\n25: hafif düzensiz\n50: belirgin şekilde yamuk\n100: çok bozuk\n\nYalnızca resmi değiştirir. Fare her zamanki gibi hareket eder."),
        ["LineArt"] = ("Photo to line drawing (0-100)", "Fotoğraftan çizgi resim (0-100)"),
        ["Tip_LineArt"] = (
            "Keeps only what is darker than its surroundings. A photo with shadows becomes a line drawing, where the luminance threshold alone would give large black areas.\n\n0: off\n30: clear lines only\n60: a good start\n100: nearly every detail, also noise\n\nThe luminance threshold is not used with this.",
            "Yalnızca çevresinden koyu olan yerleri bırakır. Parlaklık eşiği tek başına büyük siyah alanlar verirken bu, gölgeli bir fotoğrafı çizgi resme çevirir.\n\n0: kapalı\n30: yalnızca belirgin çizgiler\n60: iyi bir başlangıç\n100: neredeyse her ayrıntı, gürültü de dâhil\n\nBunda parlaklık eşiği kullanılmaz."),
        ["Dither"] = ("Shades of grey with dots", "Gri tonları noktayla göster"),
        ["Tip_Dither"] = (
            "Shows dark and light areas with dots that are more or less dense, like in a newspaper. Photos keep their shades although only black is drawn.\n\nThis gives thousands of dots and takes long. Use a small image and look at the estimated time. It has no effect together with the line drawing.",
            "Koyu ve açık yerleri gazete baskısındaki gibi sık ya da seyrek noktalarla gösterir. Yalnızca siyah çizilse de fotoğrafın tonları kalır.\n\nBinlerce nokta oluşur ve çizim uzun sürer. Küçük bir resim kullan, tahmini süreye bak. Çizgi resim açıkken etkisi yoktur."),
        ["PaletteGrid"] = ("Whole palette:", "Bütün palet:"),
        ["Tip_PickGrid"] = (
            "Reads a whole palette with two clicks. Enter how many colours are next to each other and how many rows there are. Press \"Pick\", click the middle of the first colour at the top left, then the middle of the last one at the bottom right.\n\nThe colours must be evenly spaced.",
            "Bütün paleti iki tıkla okur. Yan yana kaç renk ve kaç satır olduğunu yaz. \"Seç\"e bas, önce sol üstteki ilk rengin, sonra sağ alttaki son rengin ortasına tıkla.\n\nRenklerin arası eşit olmalı."),
        ["PickGridHint"] = (
            "Click the first colour at the top left,\nthen the last one at the bottom right. Escape: cancel",
            "Önce sol üstteki ilk renge,\nsonra sağ alttaki son renge tıkla. Escape: vazgeç"),
        ["ColorsFromImage"] = ("Colours of the image:", "Resmin renkleri:"),
        ["ExtractColors"] = ("Find", "Bul"),
        ["Tip_ExtractColors"] = (
            "Replaces the list with the colours that fit your image best. Enter how many you want. More colours look better but take longer.\n\nMade for games where you can type a colour code. With a fixed palette, pick the colours from the screen instead.",
            "Listeyi, resmine en uygun renklerle değiştirir. Kaç renk istediğini yaz. Renk arttıkça resim güzelleşir ama çizim uzar.\n\nRenk kodu yazılabilen oyunlar içindir. Oyunda sabit bir palet varsa renkleri ekrandan seç."),
        ["TypeHex"] = ("Type the colour code", "Renk kodunu yaz"),
        ["Tip_TypeHex"] = (
            "For games with a box for the colour code, such as FF0000. AutoDraw clicks the box, replaces the text, and presses Enter. Any colour is possible this way.\n\nThe places of the single colours are not needed then.",
            "FF0000 gibi bir renk kodu kutusu olan oyunlar için. AutoDraw kutuya tıklar, yazıyı değiştirir ve Enter'a basar. Böylece her renk kullanılabilir.\n\nBu açıkken renklerin tek tek yeri gerekmez."),
        ["HexBox"] = ("Code box:", "Kod kutusu:"),
        ["HexOpen"] = ("Click before:", "Önce tıkla:"),
        ["HexClose"] = ("Click after:", "Sonra tıkla:"),
        ["ClearHex"] = ("Forget the clicks before and after", "Önceki ve sonraki tıkı unut"),
        ["Tip_HexBox"] = ("The box where the game accepts a colour code.", "Oyunun renk kodunu kabul ettiği kutu."),
        ["Tip_HexOpen"] = (
            "Only needed if the box is hidden at first. Pick the button that opens the colour window of the game.",
            "Yalnızca kutu başta gizliyse gerekir. Oyunun renk penceresini açan düğmeyi seç."),
        ["Tip_HexClose"] = (
            "Only needed if the colour window covers the canvas. Pick the button that closes it.",
            "Yalnızca renk penceresi tuvalin üstünü örtüyorsa gerekir. Pencereyi kapatan düğmeyi seç."),
        ["Tip_ClearHex"] = ("Removes both places, so that only the code box is clicked.", "İki yeri de siler, yalnızca kod kutusuna tıklanır."),
        ["PickHexBoxHint"] = ("Click the box for the colour code in the game.\nEscape: cancel", "Oyundaki renk kodu kutusuna tıkla.\nEscape: vazgeç"),
        ["PickHexOpenHint"] = ("Click the button that opens the colours.\nEscape: cancel", "Renk penceresini açan düğmeye tıkla.\nEscape: vazgeç"),
        ["PickHexCloseHint"] = ("Click the button that closes the colours.\nEscape: cancel", "Renk penceresini kapatan düğmeye tıkla.\nEscape: vazgeç"),
        ["ColorOrder"] = ("Order:", "Sıra:"),
        ["OrderLargest"] = ("Largest first", "Önce en geniş"),
        ["OrderLight"] = ("Light to dark", "Açıktan koyuya"),
        ["OrderListed"] = ("Like the list", "Listedeki gibi"),
        ["Tip_ColorOrder"] = (
            "Which colour is drawn first.\n\nLargest first: the picture is recognisable early.\nLight to dark: dark lines end up on top and hide small overlaps. Good for thick brushes.\nLike the list: the order in which you added the colours.",
            "Hangi rengin önce çizileceği.\n\nÖnce en geniş: resim erkenden tanınır.\nAçıktan koyuya: koyu çizgiler üstte kalır ve küçük taşmaları örter. Kalın fırçada iyidir.\nListedeki gibi: renkleri eklediğin sıra."),
        ["DitherColors"] = ("Mix colours with dots", "Renkleri noktayla karıştır"),
        ["Tip_DitherColors"] = (
            "Imitates missing colours by mixing dots of the ones you have. Photos look better with few colours, seen from a distance.\n\nIt takes much longer, and it does not work with thick brushes or the bucket.",
            "Palette olmayan renkleri, var olanların noktalarını karıştırarak taklit eder. Az renkle çizilen fotoğraflar uzaktan daha iyi görünür.\n\nÇok daha uzun sürer; kalın fırça ve kovayla işe yaramaz."),
        ["Tip_PaletteUse"] = (
            "Draw this colour. Without the tick, all parts in this colour are left out, but they are not replaced by another colour.",
            "Bu rengi çiz. Tik kaldırılırsa bu renkteki yerler çizilmez, yerlerine başka renk de konmaz."),
        ["Repair"] = ("Complete missed parts at the end", "Bitince eksikleri tamamla"),
        ["Tip_Repair"] = (
            "After drawing, AutoDraw compares the canvas with how it looked before. Parts that did not change were missed by the game, so they are drawn once more.\n\nDo not cover or move the canvas while drawing. It does nothing if more than half of the picture is missing, because then another setting is wrong. It cannot remove paint that ran over the edge. The time for this is not part of the estimate.",
            "Çizim bitince AutoDraw tuvali ilk hâliyle karşılaştırır. Değişmeyen yerleri oyun kaçırmış demektir, onları bir kez daha çizer.\n\nÇizim sırasında tuvalin üstünü örtme ve yerini değiştirme. Resmin yarısından fazlası eksikse hiçbir şey yapmaz, çünkü o zaman başka bir ayar yanlıştır. Kenardan taşan boyayı silemez. Bunun süresi tahmine dâhil değildir."),

        // AI services and extending
        ["MenuExtend"] = ("Extend with AI", "Yapay Zekâ ile Genişlet"),
        ["AIModeNew"] = ("New image", "Yeni resim"),
        ["AIModeExtend"] = ("Extend the open image", "Açık resmi genişlet"),
        ["Tip_AIModeNew"] = ("Creates an image from your description.", "Yazdığın açıklamadan yeni bir resim üretir."),
        ["Tip_AIModeExtend"] = (
            "Adds more picture around the image that is open now, for example if something is cut off at the edge. You decide how much is added at each side, and what appears there. The image itself stays as it is, and you can undo this with Ctrl+Z.",
            "Şu an açık olan resmin çevresine yeni kısımlar ekler, örneğin kenarda bir şey yarım kalmışsa. Her kenara ne kadar ekleneceğini ve orada ne olacağını sen seçersin. Resmin kendisi değişmez, Ctrl+Z ile geri alabilirsin."),
        ["AIPollinations"] = ("Pollinations (free, no key)", "Pollinations (ücretsiz, anahtar gerekmez)"),
        ["AIHorde"] = ("AI Horde (free, no key, slow)", "AI Horde (ücretsiz, anahtar gerekmez, yavaş)"),
        ["AICloudflare"] = ("Cloudflare (free account and key)", "Cloudflare (ücretsiz hesap ve anahtar)"),
        ["AIOpenAi"] = ("OpenAI (paid)", "OpenAI (ücretli)"),
        ["Tip_AIService"] = (
            "Who creates the image. Your description is sent to this service, and also your image if you extend it. Do not send anything private.\n\nThe limits below belong to these services and can change.",
            "Resmi kimin üreteceği. Yazdığın açıklama bu hizmete gönderilir, genişletmede resmin de gönderilir. Özel bir şey gönderme.\n\nAşağıdaki sınırları hizmetler belirler, değişebilir."),
        ["AILimitPollinations"] = (
            "Limit: 1 image every 45 seconds, up to 768x768. Small text of the service in the corner.",
            "Sınır: 45 saniyede 1 resim, en fazla 768x768. Köşede hizmetin küçük yazısı olur."),
        ["AILimitHorde"] = (
            "Limit: no fixed number, up to 576x576 (or the same area), but there is a queue. It can take from 2 to 40 minutes. Volunteers' computers draw the image, and without a key new images are shared with a research project (LAION).",
            "Sınır: belli bir sayı yok, en fazla 576x576 (ya da aynı alan). Sıra var, 2 ile 40 dakika arası sürebilir. Resmi gönüllülerin bilgisayarları çizer. Anahtarsız üretilen yeni resimler bir araştırma projesiyle (LAION) paylaşılır."),
        ["AILimitCloudflare"] = (
            "Limit: a free amount every day, starts again at midnight UTC. About {0} more images of this kind today. With a free account it stops at the limit and costs nothing.",
            "Sınır: her gün ücretsiz bir miktar, UTC gece yarısında yenilenir. Bugün bu türden yaklaşık {0} resim daha. Ücretsiz hesapta sınır dolunca durur, para kesilmez."),
        ["AILimitOpenAi"] = (
            "Limit: no free images. Every image is billed to your OpenAI account.",
            "Sınır: ücretsiz resim yok. Her resim OpenAI hesabından ücretlendirilir."),
        ["AIExtendPollinations"] = ("This service cannot extend images. Choose another one.", "Bu hizmet resim genişletemez. Başka birini seç."),
        ["AIExtendHorde"] = ("Extending: works without a key.", "Genişletme: anahtarsız çalışır."),
        ["AIExtendCloudflare"] = ("Extending: experimental, the join can be visible.", "Genişletme: deneysel, birleşme yeri belli olabilir."),
        ["AIExtendOpenAi"] = (
            "Extending: the longest side can be three times the shortest.",
            "Genişletme: uzun kenar kısa kenarın en çok üç katı olabilir."),
        ["AIAccount"] = ("Account ID", "Hesap kimliği (Account ID)"),
        ["AIToken"] = ("API token", "API anahtarı (API token)"),
        ["AIKeyOptional"] = ("Key (optional, shorter queue)", "Anahtar (isteğe bağlı, sıra kısalır)"),
        ["AIKeyNeeded"] = ("API key", "API anahtarı"),
        ["Tip_AIAccount"] = (
            "The account ID of your free Cloudflare account. Open Workers AI on the Cloudflare page and choose \"Use REST API\" to see it.",
            "Ücretsiz Cloudflare hesabının kimliği. Cloudflare sayfasında Workers AI'yi açıp \"Use REST API\"yi seçince görünür."),
        ["Tip_AIKey"] = (
            "Your personal key for this service. It is stored unencrypted in the settings file on this computer, so do not share that file. Empty the box to delete it.",
            "Bu hizmetten aldığın kişisel anahtar. Bu bilgisayardaki ayar dosyasında şifrelenmeden saklanır, o dosyayı kimseyle paylaşma. Silmek için kutuyu boşalt."),
        ["AIGetKey"] = ("Get a key", "Anahtar al"),
        ["Tip_AIGetKey"] = (
            "Opens the page of this service in your browser, where you can create a key.\n\nCloudflare: create a free account, open Workers AI, choose \"Use REST API\" and then \"Create a Workers AI API Token\".",
            "Tarayıcında bu hizmetin anahtar sayfasını açar.\n\nCloudflare: ücretsiz hesap aç, Workers AI'ye gir, \"Use REST API\"yi, sonra \"Create a Workers AI API Token\"ı seç."),
        ["AINewWatermark"] = ("Describe the image", "İstediğin resmi İngilizce anlat"),
        ["AIExtendWatermark"] = (
            "What should appear outside the edges? For example: green meadow with trees, blue sky",
            "Kenarların dışında ne olsun? İngilizce yaz, örneğin: green meadow with trees, blue sky"),
        ["Tip_AIExtendPrompt"] = (
            "Describe what the AI draws outside the edges of your image. If you leave this empty, it continues what is there.\n\nThese services understand English best, so use short English words if the result does not fit.",
            "Yapay zekânın resminin dışına ne çizeceğini İngilizce anlat. Boş bırakırsan var olanı sürdürür.\n\nBu hizmetler en iyi İngilizce anlar. Kısa ve basit kelimeler yeterli."),
        ["Tip_AIShape"] = ("The shape of the new image.", "Yeni resmin biçimi."),
        ["AISquare"] = ("Square", "Kare"),
        ["AILandscape"] = ("Landscape", "Yatay"),
        ["AIPortrait"] = ("Portrait", "Dikey"),
        ["AILeft"] = ("Left %", "Sol %"),
        ["AIRight"] = ("Right %", "Sağ %"),
        ["AITop"] = ("Top %", "Üst %"),
        ["AIBottom"] = ("Bottom %", "Alt %"),
        ["Tip_AIMargins"] = (
            "How much is added at each side, as a percentage of the image. 0 adds nothing, 100 adds the whole width or height once more. Small steps of about 25 fit better than one large step.",
            "Her kenara ne kadar ekleneceği, resmin yüzdesi olarak. 0 bir şey eklemez, 100 resmin genişliği ya da yüksekliği kadar ekler. 25 gibi küçük adımlar tek büyük adımdan daha iyi uyar."),
        ["Tip_AIPicture"] = ("Your image, and in blue the area that will be added.", "Resmin ve mavi renkte eklenecek alan."),
        ["AIExtend"] = ("Extend", "Genişlet"),
        ["AICancel"] = ("Cancel", "Vazgeç"),
        ["AIWait"] = ("In the queue, about {0} left", "Sırada, yaklaşık {0} kaldı"),
        ["AIWorking"] = ("Waiting for the image...", "Resim bekleniyor..."),
        ["AINoImage"] = ("Open an image first.", "Önce bir resim aç."),
        ["AINoPrompt"] = ("Describe the image first.", "Önce istediğin resmi anlat."),
        ["AINoMargins"] = ("Enter how much to add at one side at least.", "En az bir kenara ne kadar ekleneceğini yaz."),
        ["AINoCloudflare"] = (
            "Cloudflare needs your account ID and an API token. Both are free: press \"Get a key\".",
            "Cloudflare için hesap kimliği ve API anahtarı gerekiyor. İkisi de ücretsiz: \"Anahtar al\"a bas."),
        ["AINobodyFree"] = (
            "Nobody can draw this image at the moment. Try again later, or choose another service.",
            "Şu an bu resmi çizebilecek kimse yok. Sonra yeniden dene ya da başka bir hizmet seç."),
        ["AITooLong"] = (
            "The service did not answer in time. Try again later, or choose another service.",
            "Hizmet zamanında yanıt vermedi. Sonra yeniden dene ya da başka bir hizmet seç."),
        ["AICensored"] = (
            "The service did not allow this image. Change the description.",
            "Hizmet bu resme izin vermedi. Açıklamayı değiştir."),
        ["AIImageChanged"] = (
            "Another image was opened in the meantime, so the extended image was not used.",
            "Bu arada başka bir resim açıldığı için genişletilen resim kullanılmadı.")
    };
}
