# Rust Legacy eklentileri

s&box üzerindeki Rust Legacy sunucusu için yazılmış eklentilerin kaynak kodu. Bu repo özeldir, kod başkasıyla paylaşılmasın.

Modeller, sesler ve dokular burada **yok**. Bir kısmı başkalarının eseri ve bazılarını yeniden dağıtmak yasak. Nereden alındıkları ve izin durumları [KAYNAKLAR.md](KAYNAKLAR.md) dosyasında.

## Kurulum
1. İstediğin eklentinin `.cs` dosyasını `data/redfive/rustlegacy/plugins/` klasörüne koy.
2. Varsa `config/` içindeki `.json` dosyasını `plugins/config/` klasörüne koy.
3. `plugins/enabled.txt` içine eklentinin adını yaz. Örnek: [enabled.ornek.txt](enabled.ornek.txt).
4. Sunucu değişikliği kendisi görür. Konsolda `rl_plugins` durumu, `rl_plugins_reload` yeniden başlatmayı verir.

## Model yolları
Kodlar modelleri `models/...` ve `sounds/...` yollarıyla arar. Kendi modelini kullanmak için aynı yola koy ya da eklentinin ayar dosyasındaki yolu değiştir. ZombieHorde ve Barber gibi eklentilerde animasyon adları ve kemikler de modele uymalı.

## Eklentiler
| Eklenti | Ne yapar | Kendi modeli veya sesi gerekir mi |
| --- | --- | --- |
| [ApacheHeli](eklentiler/ApacheHeli/) | Apache helikopter | Evet |
| [BtrDevriye](eklentiler/BtrDevriye/) | BTR devriyesi (APC) | Evet |
| [RoketAtar](eklentiler/RoketAtar/) | Roketatar (RPG-7) | Evet |
| [ZombieHorde](eklentiler/ZombieHorde/) | Zombi sürüleri | Evet |
| [ZombieSkin](eklentiler/ZombieSkin/) | Zombi görünümleri | Evet |
| [Barber](eklentiler/Barber/) | Berber | Evet |
| [StoneBuild](eklentiler/StoneBuild/) | Taş yapı parçaları | Evet |
| [Garage](eklentiler/Garage/) | Garaj | Evet |
| [ToolCupboard](eklentiler/ToolCupboard/) | Alet dolabı (TC) | Evet |
| [AracMasasi](eklentiler/AracMasasi/) | Araç tezgâhı | Evet |
| [Tabela](eklentiler/Tabela/) | Tabela | Evet |
| [Dekor](eklentiler/Dekor/) | Dekor eşyaları | Evet |
| [EnkazYol](eklentiler/EnkazYol/) | Yol enkazları ve binalar | Evet |
| [UzakCiglik](eklentiler/UzakCiglik/) | Uzak çığlıklar | Evet |
| [BotSavasi](eklentiler/BotSavasi/) | Bot savaşı | Hayır |
| [FreeCam](eklentiler/FreeCam/) | Serbest kamera | Hayır |
| [Teleport](eklentiler/Teleport/) | Işınlanma | Hayır |
| [Yerler](eklentiler/Yerler/) | Haritaya model koyma | Hayır |
| [Dil](eklentiler/Dil/) | Dil (Türkçe / İngilizce) | Hayır |
| [Welcome](eklentiler/Welcome/) | Karşılama | Hayır |
| [Give](eklentiler/Give/) | Eşya menüsü | Hayır |
| [Creative](eklentiler/Creative/) | Uçma | Hayır |

Dil eklentisi isteğe bağlıdır ama Türkçe yazılar ondan gelir. Garage, Tabela, Dekor ve AracMasasi, ToolCupboard açıksa onun korumasına uyar.

Eşya ikonları https adresinden yüklenir, adresleri ayar dosyalarından değiştirebilirsin.
