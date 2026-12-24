# Dil: Dil (Türkçe / İngilizce)

Bütün eklentilerin yazılarını oyuncunun seçtiği dilde gösterir. Türkçe tablo bu dosyanın içindedir. Bu eklenti yoksa diğerleri İngilizce çalışır.

## Komutlar
- `/lang` veya `/dil` menü
- `/lang tr`, `/lang en`
- `/lang votes` (admin) yeni dil oyları

## Kurulum
`Dil.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `Dil` satırını ekle. Ayarlar `config/Dil.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Gerekmez.

## Not
Diğer eklentiler şöyle sorar: `CallPlugin( "Dil", "t", steamId, english )`.
