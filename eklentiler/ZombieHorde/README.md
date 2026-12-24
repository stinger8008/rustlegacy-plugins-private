# ZombieHorde: Zombi sürüleri

Adayı üç zombi türüyle doldurur: yürüyen, koşan ve asker. Radyasyon bölgelerinde yoğundurlar, silah sesine gelirler, bazen sürü hâlinde çıkarlar.

## Komutlar
- `/horde` veya `/zombiler` sayıyı gösterir
- `/horde clear` hepsini kaldırır
- `/horde walker|runner|soldier` önüne bir tane çıkarır

## Kurulum
`ZombieHorde.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `ZombieHorde` satırını ekle. Ayarlar `config/ZombieHorde.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/zombies/*`, `sounds/zombies/*`. Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
ZombieSkin eklentisi de açık olmalı: oyunculara addon'u o yükletir.
