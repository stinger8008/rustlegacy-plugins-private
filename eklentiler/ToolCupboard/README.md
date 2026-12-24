# ToolCupboard: Alet dolabı (TC)

Konduğu üssü korur: çevresinde yalnızca sahibi ve eklediği kişiler inşa edebilir. E menüsüyle oyuncu ya da takım eklenir.

## Komutlar
- `/tc add <ad>`
- `/tc remove <ad>`
- `/tc list`
- `/tc admin` adminin kuralı aşmasını açar veya kapatır
- `/tc give` (admin) bir dolap verir

## Kurulum
`ToolCupboard.cs` dosyasını sunucunun `plugins/` klasörüne koy, `enabled.txt` içine `ToolCupboard` satırını ekle. Ayarlar `config/ToolCupboard.json` dosyasında. Kopyalamazsan ilk açılışta varsayılan ayarlarla oluşur.

## Model ve ses
Repoda yok, `models/toolcupboard/*` (yoksa oyunun kendi dolabı görünür). Kaynaklar: [KAYNAKLAR.md](../../KAYNAKLAR.md).

## Not
Diğer eklentiler bir şey koymadan önce buna sorar: `CallPlugin( "ToolCupboard", "blocked", steamId, x, y )`.

`generator/mesh_tex.py` modeli üretir. `AracMasasi/generator/mesh_tex.py` dosyasını kullanır, klasör düzenini bozma.
