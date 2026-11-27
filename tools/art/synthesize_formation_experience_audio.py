"""Render the approved original formation experience cues at 48 kHz stereo.

The synthesis originally ran on the preview timeline. Rebase each cue at its
onset for independent playback and retain all of the original PCM samples.
Requires NumPy and SciPy.
"""

from pathlib import Path

import numpy as np
from scipy.io.wavfile import write
from scipy.signal import butter, resample_poly, sosfilt

RATE = 48_000
DURATION = 3.7
rng = np.random.default_rng(7747)
mix = np.zeros((round(RATE * DURATION), 2), dtype=np.float64)


def clock(seconds):
    return np.arange(round(RATE * seconds)) / RATE


def ease(value):
    x = np.clip(value, 0, 1)
    return x * x * (3 - 2 * x)


def noise(seconds, low, high):
    source = rng.standard_normal(round(RATE * seconds))
    return sosfilt(butter(2, [low, high], btype="bandpass", fs=RATE, output="sos"), source)


def phase_for(frequency):
    return 2 * np.pi * np.cumsum(frequency) / RATE


def decay_at(t, at, attack, decay):
    local = np.maximum(t - at, 0)
    return ease(local / attack) * np.exp(-local / decay)


def add(left, right, at):
    start = round(at * RATE)
    mix[start : start + left.size] += np.column_stack((left, right))


# The purchase button is a subtle, tactile contact before the larger cue.
click_length = 0.041
tick_time = clock(click_length)
click = decay_at(tick_time, 0, 0.0034, 0.010) * (1 - ease((tick_time - 0.022) / 0.016))
mechanical = click * (
    0.065 * np.sin(2 * np.pi * (340 * tick_time - 650 * tick_time**2))
    + 0.064 * noise(click_length, 760, 3100)
)
add(0.79 * mechanical, 0.63 * mechanical, 0.760)

cue_length = 0.72
t = clock(cue_length)
tone_fade = 1 - ease((t - 0.136) / 0.127)
lift = ease(t / 0.052) * np.exp(-t / 0.092) * tone_fade
f_body = 478 * np.exp(ease(t / 0.147) * np.log(830 / 478))
phase = phase_for(f_body)
f_texture = 1040 * np.exp(ease(t / 0.157) * np.log(1800 / 1040))
texture_phase = phase_for(f_texture)
tone = lift * (
    0.43 * np.sin(phase + 0.12 * np.sin(texture_phase))
    + 0.087 * np.sin(texture_phase + 0.07 * np.sin(phase))
)
wisp = ease(t / 0.047) * np.exp(-t / 0.083) * (1 - ease((t - 0.162) / 0.21))
swoosh = 0.21 * wisp * (
    0.48 * noise(cue_length, 550, 1450)
    + 0.51 * noise(cue_length, 1400, 2600)
    + (0.13 + 0.18 * ease(t / 0.135)) * noise(cue_length, 2100, 3450)
)

# Attack/confirmation is internal to the sweep, so it reads as one motion.
hit_time = 0.059
impact = decay_at(t, hit_time, 0.0068, 0.035)
local = np.maximum(t - hit_time, 0)
contact = impact * (
    0.164 * np.sin(2 * np.pi * (208 * local - 490 * local**2))
    + 0.112 * noise(cue_length, 820, 3100)
    + 0.075 * np.sin(2 * np.pi * 920 * local + 0.5)
    + 0.019 * np.sin(2 * np.pi * 1750 * local + 1.0)
)

# High stereo air is a soft continuation of the sweep through cap reveal.
# A slow decay into the arrow avoids a separate bell, note, or echo.
air_shape = ease((t - 0.067) / 0.13) * np.exp(-np.maximum(t - 0.068, 0) / 0.28)
air_shape *= 1 - ease((t - 0.46) / 0.245)
air_mid = noise(cue_length, 2370, 3440)
air_side = noise(cue_length, 2730, 3690)
air_left = air_shape * (0.027 * air_mid + 0.019 * air_side)
air_right = air_shape * (0.027 * air_mid - 0.019 * air_side)
c = tone + swoosh + contact
pan = ease(t / 0.36)
add((0.741 - 0.066 * pan) * c + air_left, (0.671 + 0.066 * pan) * c + air_right, 1.070)

mix = sosfilt(butter(2, 110, btype="highpass", fs=RATE, output="sos"), mix, axis=0)
mix = sosfilt(butter(2, 4500, btype="lowpass", fs=RATE, output="sos"), mix, axis=0)
mix *= 10 ** (-8.4 / 20) / np.max(np.abs(resample_poly(mix, 4, 1, axis=0)))
mix[round(1.81 * RATE) :] = 0
pcm = np.rint(mix * 32767).astype(np.int16)
root = Path(__file__).resolve().parents[2] / "Assets" / "Audio" / "SFX" / "Resources"
for name, start, end in (
    ("formation-experience-purchase", 0.760, 0.805),
    ("formation-experience-level", 1.070, 1.810),
):
    clip = pcm[round(start * RATE):round(end * RATE)]
    write(root / f"{name}.wav", RATE, clip)
