# Barber: Berber

Oyuncu saç ve sakal seçer, karakterinde 3B olarak görür ve kaydeder. Ölünce ve yeniden bağlanınca geri gelir. Kask saçı gizler.

## Komutlar
- `/barber` pencereyi açar
- `/barber ayar` (admin) saçın ve sakalın yerini kaydırıcılarla ayarlar

## Kurulum
`Barber.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `Barber` satırını ekle. Ayarlar `config/Barber.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/barber/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
`araclar/barber_uygula.py`, `/barber ayar` ile kaydedilen değerleri modellere işler. Çalışması için addon projesinde `_araclar/barber_base` klasöründeki temel modeller gerekir, onlar bu repoda yok.
