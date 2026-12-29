# Canyon Express — Oyun Tasarım Dokümanı (GDD)

## 1. High Concept
Canyon Express, kanyonlardaki dallanan ray ağında renk kodlu istasyonlar arasında dinamik vagon zinciriyle yolcu ve VIP kargo taşıdığımız, yüksek tempolu izometrik bir 3D tren lojistik oyunudur. Oyuncu makasları doğru zamanda yönlendirerek taşmak üzere olan istasyon kuyruklarını boşaltır, hatalı sapaklarda bedelli geri sarma mekaniğiyle hattı kurtarır.

## 2. Core Loops (Temel Oyun Döngüsü)
- Mikro Döngü: Makasa yaklaşırken yön seç -> Yanlış sapakta puan (yetmezse süre) bedeliyle rotayı geri sar -> İstasyondan geçerken renk eşleşmesine göre otomatik yolcu indir/bindir -> Vagon kapasitesi ile tren hızı dengesini koru.
- Makro Döngü: İstasyonlar taşmadan ve VIP kargo süreleri dolmadan hedef teslimat kotasına ulaş -> Yeni vagonlar ve yüksek kombo çarpanları kazanarak hızlanan yolcu akışına karşı hayatta kal.

## 3. MVP (Kontroller ve Temel Mekanikler)
Kontroller:
- A / D (veya Ok Tuşları): Yaklaşan makasta sol/sağ rota seçimi (Graph<T> tabanlı ray ağı). Seçim yapılmazsa tren aynı halkada döner.
- Z: Rotayı bir düğüm geri sarma / Undo (ArrayStack<T> — LIFO). Basılı tutulursa sarmaya devam eder.
- Space / Backspace: Depodaki yedek vagonu takma / boş vagonu sökme (DoublyLinkedList<T>).
- Enter: Başla / sonraki vardiya. Esc: Duraklat. R: Tekrar oyna (duraklatma ve bitiş ekranında). M: Ses aç/kapat.

Temel Mekanikler:
- Renk Eşleşmeli Otomatik Biniş (RingQueue<T> <-> DoublyLinkedList<T>): Kırmızı, Mavi ve Sarı istasyonlarda sıraya dizilen 3D yolcular (FIFO), tren istasyondan geçerken otomatik olarak vagonlara yüklenir ve hedef renkteki istasyonda indirilerek puan kazandırır.
- İstasyon Taşma Gerilimi & VIP Kargo: İstasyonlara periyodik yeni yolcular gelir; kapasite dolmaya yaklaştığında görsel alarm yanıp söner. Kuyruğa düşen süreli altın VIP kargolar zamanında teslim edilirse ekstra puan veya yeni vagon sağlar.
- Yol Önerisi (Graph<T> + MinHeap<T>, Dijkstra): Oyun, en çok yolcunun beklediği veya gideceği istasyonu önerir ve oraya en kısa yolu rayların üstünde akan pirinç işaretlerle gösterir. Kızıl Gar ile Mavi Depo arasındaki üst ray alternatif rotadır.
- Vagon Ağırlığı ve Taktiksel Geri Sarma (ArrayStack<T>): Vagon sayısı arttıkça tek seferde taşınan yolcu ve kombo puanı artar ancak tren yavaşlar; yanlış sapağa girildiğinde Z tuşu yığıttan geçmişi çekerek treni geri sarar.

## 4. Win / Lose Conditions (Kazanma ve Kaybetme Koşulları)
- Kazanma: Belirlenen hedef teslimat kotasına veya puan sınırına istasyonlar taşmadan ulaşmak (VIP teslimatlar ve kesintisiz kombolar yüksek skor sağlar).
- Kaybetme: Herhangi bir istasyon kuyruğunun kapasitesinin dolup taşması (Queue Overflow) veya süre dolduğunda hedef teslimat kotasının tamamlanamaması.

## 5. Visual and Auditory Style (Görsel ve İşitsel Stil)
- Görsel: Yüksek açılı izometrik kamera, temiz okunabilir Low-Poly 3D stil. Sıcak kanyon tonları üzerinde renk kodlu istasyonlar (Kırmızı/Mavi/Sarı), peronda sıraya dizilen 1880 kıyafetli 3D yolcular (ceket rengi gidecekleri istasyonu gösterir), istasyon üstü taşma uyarı barları ve sade HUD göstergeleri. Arayüz teması eski tren garı: süre, teslimat ve skor yaprak çeviren gar tabelasında, yolcular kağıt bilet olarak, istasyon adları emaye levhalarda görünür; bitişte seferin biletine mühür basılır.
- İşitsel: Ritmik ray/tekerlek tıkırtısı, makas değişiminde metalik klik, otomatik yolcu indirme/bindirmede yükselen kombo tonları, geri sarmada ters mekanik efekt ve istasyon taşma uyarısında acil durum zili.

## 6. Out of Box (Kapsam Dışı)
- Serbest ray inşaatı (Sandbox/Tycoon) ve arazi düzenleme.
- Çok oyunculu (Multiplayer) modlar ve çevrimiçi liderlik tabloları.
- Raydan çıkma fiziği, çarpışma hasarı ve yakıt/kömür ekonomisi.
- Hikâye modu, sinematikler, prosedürel harita üretimi ve mobil destek.

## 7. Vardiyalar
Oyun üç vardiyadan oluşur. Sayılar kodda değil, `Assets/_Project/Data` içindeki ShiftDefinition asset'lerindedir.

| Vardiya | Hedef | Süre | Yolcu aralığı (baş -> son) |
|---|---|---|---|
| 1 | 25 | 100 sn | 5,5 -> 4,5 sn |
| 2 | 40 | 105 sn | 4,5 -> 3,1 sn |
| 3 | 55 | 110 sn | 3,7 -> 2,4 sn |

## 8. Veri Yapıları ve Big-O Notu
| Yapı | Oyundaki yeri | İşlem | Maliyet |
|---|---|---|---|
| ArrayStack<T> | Geri sarma geçmişi, vagon havuzu | Push / TryPop / TryPeek | O(1) (Push'ta büyüme anı O(n), ortalama O(1)) |
| RingQueue<T> | Peron sırası | Enqueue / Dequeue / indeks | O(1) (Enqueue'da büyüme anı O(n), ortalama O(1)) |
| DoublyLinkedList<T> | Vagon zinciri | AddLast / Remove | O(1) |
| Graph<T> | Ray ağı | AddEdge / GetNeighbors | O(1) |
| MinHeap<T> | Telgraf: en acil mesaj önce | Push / TryPop | O(log n) |
| ShortestPath<T> (Dijkstra) | Önerilen istasyona en kısa yol | TryFind | O(E log E) |
| InsertionSort | Bitişte istasyon sıralaması | SortDescending | O(n^2), sıralı listede O(n) |

Testler: Window > General > Test Runner > EditMode > Run All

Arayüz yazı tipi: Barlow Condensed (SIL Open Font License, lisans metni `Assets/_Project/Art/UI` içinde).
