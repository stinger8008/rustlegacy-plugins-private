# Garage: Garaj

İçinden araba geçen ahşap, taş ve metal garaj duvarları ile yukarı açılan garaj kapısı. Kapı kilitlenir ve şifre alır.

## Komutlar
- `/garage` veya `/garagedoor` (admin) her parçadan bir tane verir

## Kurulum
`Garage.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `Garage` satırını ekle. Ayarlar `config/Garage.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/stone/*` (StoneBuild ile aynı klasör). Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
Modelleri `StoneBuild/generator` üretir.
