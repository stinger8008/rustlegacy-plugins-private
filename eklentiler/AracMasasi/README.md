# AracMasasi: Araç tezgâhı

Oyuncular kendi araçlarını yapar: Catamount ve motosiklet. Araçlar kilitli çıkar, anahtarla açılır, anahtar kopyalanabilir, el yapımı maymuncukla çalınabilir.

## Komutlar
- `/carlock` veya `/kilit` aracı kilitler ya da açar
- `/vehicle give` veya `/arac` (admin) tezgâh ve maymuncuk verir
- `/vehicle list` (admin) kayıtlı araçlar

## Kurulum
`AracMasasi.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `AracMasasi` satırını ekle. Ayarlar `config/AracMasasi.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/vworkbench/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
Motosiklet sbox.game paketidir: `rust.motorbikea`.

`generator/` tezgâhın modelini ve ikonlarını üretir.
