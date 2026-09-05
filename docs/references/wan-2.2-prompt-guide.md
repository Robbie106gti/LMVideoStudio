# Wan 2.2 prompt guide

## Sources

- [Wan 2.2 prompting guide (PDF)](https://files.catbox.moe/vodfoq.pdf), 49 pages
- [Reddit discussion linking the guide](https://www.reddit.com/r/StableDiffusion/comments/1mc67xp/wan22_prompting_guide/)

The PDF is the primary source for prompt construction. Reddit comments are community experiments and must not silently change the qualified FastWan runtime profile.

## Prompt contract

### Text to video

Basic formula (PDF page 3):

`subject + scene + motion`

Advanced formula (PDF page 3):

`subject description + scene description + motion description + aesthetic control + stylization`

Motion may specify pace, amplitude, and visible effects. Aesthetic control can draw from lighting, time of day, framing, composition, camera angle, lens, color tone, and camera movement. Stylization is optional.

### Image to video

Formula (PDF page 4):

`motion description + camera movement`

The source image already defines the subject, setting, composition, and style. Do not waste prompt space restating them unless a particular trait must remain invariant. Name the action and its pace, then give one clear camera instruction. Use `static shot` or `fixed shot` when camera movement is unwanted.

## Wan 2.2 vocabulary groups

The guide provides tested examples for:

- light source, lighting type, and time of day;
- shot size, composition, lens, and color tone;
- subject motion and character emotion;
- basic camera moves such as push in, pull back, pan, and tilt;
- advanced camera moves such as handheld, tracking, and arc shots;
- visual styles and visual effects.

These should become constrained prompt-builder choices, not one large list appended to every prompt.

## LMVideoStudio application

For a short FastWan shot, compile the smallest prompt that expresses the intent:

1. Choose T2V or I2V structure.
2. Describe one concrete subject action, including pace only when useful.
3. Choose one camera instruction, including `static shot` when stability matters.
4. Add only the framing, lighting, color, or style controls needed for the shot.
5. Reject or warn on contradictory controls and overly crowded action sequences.

Keep typography, logos, branding, dialogue, music, and precise sound design in the finishing pipeline. The PDF's sound formula is explicitly marked for Wan 2.5, so it must not be enabled for Wan 2.2/FastWan.

## Example compiler outputs

T2V:

> A weathered mechanic in a dim garage slowly raises a newly restored motorcycle headlight and smiles with quiet pride. Medium close-up, warm practical side lighting, shallow depth of field, static shot, cinematic realism.

I2V:

> He slowly raises the motorcycle headlight and smiles with quiet pride. Subtle natural body movement, static shot.
