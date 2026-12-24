# StoneBuild: Taş yapı parçaları

Ahşap ile metal arasında bir taş yapı katı: temel, sütun, duvar, kapı çerçevesi, pencere, tavan, merdiven, rampa ve güçlendirilmiş metal kapı. Zombi çantalarından ara sıra hazır parça da düşer.

## Komutlar
- `/stone` her parçadan bir tane verir
- `/stone bp` her blueprint'ten bir tane verir

## Kurulum
`StoneBuild.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `StoneBuild` satırını ekle. Ayarlar `config/StoneBuild.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/stone/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
`generator/` modelleri ve dokuları sıfırdan üretir:

```
python mesh.py CIKTI
python tex.py CIKTI/textures
```
