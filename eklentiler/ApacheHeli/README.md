# ApacheHeli: Apache helikopter

Rust'taki devriye helikopteri gibi davranan AH-64. Belli aralıklarla haritaya girer, kasabaların üstünde devriye gezer, elinde silah olanı önce uyarır, sonra ateş eder. Vurulunca düşer, yanan sandıklar ve sökülebilir bir enkaz bırakır.

## Komutlar
- `/heli` çağırır
- `/heli here` yakınına çağırır
- `/heli stop` kaldırır
- `/heli info` can ve hasar değerleri
- `/heli yaw <derece>` modelin yönü

## Kurulum
`ApacheHeli.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `ApacheHeli` satırını ekle. Ayarlar `config/ApacheHeli.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/apache/*`, `sounds/apache/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).
