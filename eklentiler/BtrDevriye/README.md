# BtrDevriye: BTR devriyesi (APC)

Adanın yolunda dolaşan zırhlı araç. Tekerlekleri döner, kulesi hedefe bakar, yaklaşanı geri sayımla uyarır, sonra 30 mm top ve makineli ile ateş eder. Yok edilince sandık bırakır.

## Komutlar
- `/btr` nerede olduğunu söyler
- `/btr here` / `burada`
- `/btr stop` / `dur`
- `/btr point add <ad>` / `nokta ekle` kendi rotan için nokta
- `/btr points` / `noktalar`
- `/btr info`

## Kurulum
`BtrDevriye.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `BtrDevriye` satırını ekle. Ayarlar `config/BtrDevriye.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/btr82/*`, `sounds/btr82/*`, ayrıca iz mermisi için `models/apache/tracer.vmdl`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).
