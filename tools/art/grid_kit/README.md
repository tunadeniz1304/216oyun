# grid_kit - zemin + duvar parca seti (M13 asama 1)

Saf 2D, deterministik betik; **yalniz Python standart kutuphanesi** (PNG yazma/okuma dahil, Pillow gerekmez).
Kapsam: zemin elmasi, arka-sol duvar, arka-sag duvar, serbest uc ve ic kose kapagi. Kolon yok, kose duz ve kare
(iki duvar yuzu tek dikey cizgide bulusur, pah yok). Yuzeyler duz renkli yer tutucudur; doku sonraki asama.

## Komut satiri

```
python -I build_grid_kit.py --out <klasor>                 # tum skin'ler
python -I build_grid_kit.py --out <klasor> --skin mint_teal
python -I build_grid_kit.py --list-skins
python -I -m unittest discover -s tools/art/grid_kit -p "test_*.py" -v   # repo kokunden
```

Ayarlar (`Config`, varsayilanlar `build_grid_kit.py` ustunde): `--wall-height-px 147` (1,15 wu; kapak dahil toplam),
`--thickness-px 14` (cift; ~0,21 hucre, kapak bandi da bu), `--lambri-share 0.31`, `--skirting-px 7`, `--rail-px 3`,
`--outline` (duvar yuzlerine 1 px #29202B kontur; zemin hic konturlanmaz). Katman paylari (varsayilan 147 px):
kapak 14 (%9,5), duvar yuzu 87 (%59), lambri 46 (%31; ust cita 3 + alt supurgelik 7 dahil).

Cikti (`dark_slate` M13-QA-04 ile acildi: zemin/yuzler arka plandan ayrisir): `<out>/<skin>/{floor_tile,wall_left_seg,wall_right_seg,wall_left_end,wall_right_end,corner_inner}.png`,
`<out>/<skin>/poc_room.png` (+`poc_room_grid.png`: zemin hucre kenarlari koyultulmus hata ayiklama gorunumu),
`<out>/pivots.json` (skin'den bagimsiz, tek dosya), `<out>/poc_room.png` (varsayilan skin). PNG'ler repoya komitlenmez.

## Sozlesme (PPU 128, hucre 1,0 x 0,5 wu = 128x64 px; `BuildIsometricGridMath` ile ayni)

| Parca | Boyut (px) | Pivot px (sol-ust) | Pivot Unity (0-1, y alttan) | Pivot nereye konur |
| --- | --- | --- | --- | --- |
| `floor_tile` | 128x64 | 64,32 | 0,5 / 0,5 | hucre merkezi (`GridCellCenterToWorld`) |
| `wall_left_seg` | 92x172 | 46,156 | 0,5 / 0,093 | hucre (0,k) merkezi + (-0,25, +0,125) wu = sol-ust kenarin orta noktasi |
| `wall_right_seg` | 92x172 | 46,156 | 0,5 / 0,093 | hucre (k,0) merkezi + (+0,25, +0,125) wu |
| `wall_left_end` | 14x140 | 14,140 | 1,0 / 0,0 | duvarin son hucresinin (0,N-1) sol kosesi: merkez + (-0,5, 0) |
| `wall_right_end` | 14x140 | 0,140 | 0,0 / 0,0 | son hucrenin (N-1,0) sag kosesi: merkez + (+0,5, 0) |
| `corner_inner` | 28x147 | 14,147 | 0,5 / 0,0 | hucre (0,0) ust kosesi: merkez + (0, +0,25) |

(Boyutlar varsayilan ayar icin; gercek degerler her kosumda `pivots.json` icindedir. Yukseklik/kalinlik ayari degisirse boyutlar degisir.)

- Duvar tabani zemin elmasinin ust-sol / ust-sag kenarina oturur; kalinlik odanin **disina** dogrudur, zemin kisilmaz.
- Duvar ve zemin parcalari piksel olarak ayrik (yari-acik piksel merkezi testi): zemin-zemin ve zemin-duvar arasinda bosluk ve ust uste binme yok. Tek istisna **duvar segmentlerinin birlesim tasmasi** (asagida, M13-QA-03). Esya siralamasi kod tarafindadir.
- **Dikis onleme (M13-QA-03):** oyunda parcalar Bilinear + tam sayi olmayan olcekle cizilir; saydam komsu texeli siyah (0,0,0,0) oldugundan her segmentin dikey birlesim kenari yari saydam + koyulasmis texel verir -> hucre basina ince koyu dikis. Iki onlem: (1) `SEAM_OVERLAP_PX` (2 px): `wall_left_seg` kose tarafindaki (k-1), `wall_right_seg` uc tarafindaki (k+1) komsu segmentin birlesim sutunlarini ayni renkle tekrar icerir (kutu boyutu/pivot AYNI, <=3 px kutu disina tasan kapak ucu kirpilir); duvar yuzu hucre boyunca duz/periyodik oldugundan renk cakismasi yoktur. (2) `bleed_transparent_rgb`: duvar/uc/kose parcalarinda alfa=0 piksellerin RGB'si en yakin opak renge boyanir (alfa 0 kalir; 2 gecis). Zemin parcasi dokunulmaz (zemin hucre cizgileri istenen izgara okumasi). Cizim sirasi bagimliligi: sol segment k, k-1'in uzerine biner (ayni renk); sag segment k, k+1'in altinda kalir (k+1 sonra cizilir). Son sag segmentin tasmasi serbest uc parcasiyla ayni siralamada (esit `sortingOrder`) - uc parcasi sonra cizilirse (planlayici sirasi) fark yok; tersi olursa uc yuzunun ilk 2 sutunu yuz rengi gorunur.
- Segment k. hucre icin 64 px yatay / 32 px dikey kaydirilarak tekrarlanir (sol: (-64,+32), sag: (+64,+32)); tum segmentler ayni PNG.
- Uc parcasi yalniz duvar dizisinin **son** hucresinde (sol: y yonunde, sag: x yonunde) segmentin yaninda yer alir; kose kapagi yalniz arka kosede.
- Sol/sag duvar ayri cizilir (flipX degil; sol yuz %12 koyu, sag aydinlik). Her parca yalniz gorunen yuzleri icerir (ust, +x, +y).

## Yeni skin ekleme

`build_grid_kit.py` icindeki `SKINS` sozlugune bir satir: `"ad": dict(floor, cap, face, lambri, rail, skirting, end, outline)`
(hex). Baska bir sey gerekmez; geometri/alfa maskesi degismez (test her skin icin alfa maskelerinin ayni oldugunu dogrular).

## Doku (texture) skin'i ileride nasil takilir

Renkler `FlatSkin.color(material, side, u, v)` arayuzunden gelir. Material: `floor|cap|face|rail|lambri|skirting|end`;
`u,v` yuzey koordinatidir (duvar yuzunde u = hucre ici duvar boyunca 0..128, v = zeminden yukseklik px; zeminde hucre ici
x,y). Doku skin'i ayni imzali bir sinif yazar ve dokuyu `(u,v)` ile ornekler; her segment ayni PNG oldugundan doku
yatayda 1 hucre (128 q) periyotlu dikissiz olmalidir. Katman sinirlari (`Config`) geometride kalir; doku yalniz boyar.
`SKINS` yerine bu sinif `get_skin` sonucu olarak verilir.

## Sinirlar

- Birlesim tasmasi yuzunden `compose_room` artik Unity cizim sirasiyla (`draw_sequence`) birlestirir ve (ust uste binme, renk cakismasi) sayisi da dondurur; cakisma 0 olmalidir.
- `--outline` acikken son segment serbest uc kapagi yakininda birkac kontur pikseli ic segmentten farkli olabilir; varsayilan (kontur kapali) kompozit dogrudan cizimle bayt bayt aynidir.
- Kapi/pencere, alcak kesit duvar, duvar nesnesi slotlari, neon sonraki asama.
