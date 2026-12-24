# EnkazYol: Yol enkazları ve binalar

Yol kenarına rastgele araba enkazları koyar, bazılarının yanında sandık olur. Admin, kalıcı bina da yerleştirebilir.

## Komutlar
- `/prop` menü
- `/prop ev` tıkla koy
- `/prop sil`
- `/prop yukselt -50` santimetre
- `/prop liste`
- `/araba yenile` enkazları yeniden dağıtır
- `/araba git`
- `/araba ac | kapat`

## Kurulum
`EnkazYol.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `EnkazYol` satırını ekle. Ayarlar `config/EnkazYol.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/gmprop/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).
