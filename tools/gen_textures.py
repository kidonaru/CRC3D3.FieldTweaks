"""地面用のアニメ調テクスチャを生成して textures/ へ書き出す。

使い方: python tools/gen_textures.py
要るもの: numpy, Pillow

ファイル名は差し替え先のマテリアル名。色はゲームの元テクスチャの平均色に合わせる
(TARGETS の mean。元テクスチャは再配布できないので、色だけを数値で持つ)。
"""
import os

import numpy as np
from PIL import Image

SIZE = 2048
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'textures')

# (マテリアル名, 塗り方, 乱数の種, 元テクスチャの平均色 RGB)
TARGETS = [
    ('crc_SquarePark_001', 'sand', 11, (0.9236, 0.8390, 0.7093)),
    ('crc_SquarePark_002', 'grass', 12, (0.5283, 0.7194, 0.2148)),
    ('crc_SquarePark_003', 'stone', 13, (0.8745, 0.8838, 0.9022)),
    ('crc_SquarePark_004', 'stone', 14, (0.7307, 0.7291, 0.7457)),
    ('crc_SquarePark_006', 'white', 16, (0.9335, 0.9343, 0.9335)),
    ('crc_SquarePark_007', 'white', 17, (0.9666, 0.9666, 0.9666)),
    ('crc_AmusementArea_Pathway', 'stone', 21, (0.7770, 0.7806, 0.7770)),
]


def make_band(rng):
    def band(lo, hi):
        """周期境界のままの帯域ノイズ (平均 0・標準偏差 1)。lo〜hi はタイル 1 枚あたりの波の数"""
        spectrum = np.fft.fft2(rng.standard_normal((SIZE, SIZE)))
        radius = np.hypot(np.fft.fftfreq(SIZE)[None, :] * SIZE, np.fft.fftfreq(SIZE)[:, None] * SIZE)
        mask = np.exp(-(radius / hi) ** 2) * (1 - np.exp(-(radius / lo) ** 2))
        noise = np.real(np.fft.ifft2(spectrum * mask))
        return (noise - noise.mean()) / noise.std()
    return band


def step(x, edge, soft):
    return np.clip((x - edge) / soft + 0.5, 0, 1)


def painted(mean, band, amp, hue):
    """筆で塗ったような淡い色面。amp は濃淡の強さ、hue は濃淡に応じた色の寄せ方 (RGB の重み)"""
    wobble = 0.22 * band(20, 60)
    big = band(2, 5) + wobble
    mid = band(6, 14) + wobble
    tone = 1.0 + amp * (-0.030 * step(big, 0.5, 0.25) + 0.022 * step(-big, 0.7, 0.25)
                        - 0.016 * step(mid, 1.0, 0.20) + 0.014 * step(-mid, 1.2, 0.20))
    img = mean[None, None, :] * tone[..., None]
    img *= 1 + (tone - 1)[..., None] * np.asarray(hue)[None, None, :]
    return img


def sand(mean, band):
    """砂地。淡い色面に、単色の小石と短い落ち影をまばらに置く"""
    img = painted(mean, band, 1.0, (0, 0, 0.5))
    pebble = band(50, 110)
    threshold = np.quantile(pebble, 0.994) + 0.12
    mask = step(pebble, threshold, 0.06)
    is_light = (band(20, 40) > 0)[..., None]
    stone = np.where(is_light, mean * np.array([1.07, 1.08, 1.12]), mean * np.array([0.86, 0.84, 0.84]))
    shadow = step(np.roll(np.roll(pebble, 4, axis=0), -3, axis=1), threshold, 0.06) * (1 - mask)
    img *= (1 - 0.10 * shadow)[..., None]
    return img * (1 - mask[..., None]) + stone * mask[..., None]


def grass(mean, band):
    """芝。暗い面を青緑、明るい面を黄緑へ寄せた色面に、小さな明暗の点描を 2 段重ねる"""
    img = painted(mean, band, 2.2, (0.6, 0, -0.8))
    dab = band(45, 110) + 0.4 * band(120, 260)
    light = step(dab, 1.15, 0.10)[..., None]
    dark = step(-dab, 1.25, 0.10)[..., None]
    img = img * (1 - light) + img * np.array([1.10, 1.07, 0.92]) * light
    img = img * (1 - dark) + img * np.array([0.84, 0.90, 0.95]) * dark
    return img


def plain(amp):
    return lambda mean, band: painted(mean, band, amp, (0, 0, -0.3))


KINDS = {'sand': sand, 'grass': grass, 'stone': plain(0.9), 'white': plain(0.6)}


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, kind, seed, mean in TARGETS:
        mean = np.asarray(mean, dtype=np.float64)
        img = KINDS[kind](mean, make_band(np.random.default_rng(seed)))
        # float32 のまま平均を取る形は採らない。400 万画素の総和で桁落ちして色がずれる
        img *= (mean / img.mean(axis=(0, 1)))[None, None, :]
        path = os.path.join(OUT_DIR, name + '.png')
        Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path)
        print(kind, os.path.normpath(path))


if __name__ == '__main__':
    main()
