"""Makes the book's two text fonts: IM Fell English with clear lining digits and chemists' small ones.

Fell's own old-style 1 and 0 read as I and o, which will not do for a game full of numbers.
The digits come from EB Garamond. Both fonts are under the SIL Open Font License, so the result is too,
under a new name as that licence asks.

    python3 Tools/art/fonts.py <fell.ttf> <garamond.ttf> <out.ttf> "Silvae Roman"
"""
import sys
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

fell_file, garamond_file, out, name = sys.argv[1:]
fell, garamond = TTFont(fell_file), TTFont(garamond_file)
cmap, source, shapes = fell.getBestCmap(), garamond.getBestCmap(), garamond.getGlyphSet()


def height(font, char):
    glyphs = font.getGlyphSet()
    pen = BoundsPen(glyphs)
    glyphs[font.getBestCmap()[ord(char)]].draw(pen)
    return pen.bounds[3]


scale = 0.96 * height(fell, 'H') / height(garamond, 'H')
new = {}
for code in list(range(ord('0'), ord('9') + 1)) + list(range(0x2080, 0x208A)):
    recording = DecomposingRecordingPen(shapes)
    shapes[source[code]].draw(recording)
    pen = TTGlyphPen(None)
    recording.replay(TransformPen(pen, (scale, 0, 0, scale, 0, 0)))
    glyph = pen.glyph()
    target = cmap.get(code) or 'uni%04X' % code
    glyph.recalcBounds(fell['glyf'])
    new[code] = target
    fell['glyf'][target] = glyph
    fell['hmtx'][target] = (round(garamond['hmtx'][source[code]][0] * scale), getattr(glyph, 'xMin', 0))
for table in fell['cmap'].tables:
    if table.isUnicode():
        table.cmap.update(new)
fell['maxp'].numGlyphs = len(fell.getGlyphOrder())

for tag in ('fpgm', 'prep', 'cvt ', 'DSIG', 'hdmx', 'VDMX', 'LTSH', 'kern'):  # hints and pairs no longer fit
    if tag in fell:
        del fell[tag]
for glyph in fell['glyf'].glyphs.values():
    if not isinstance(glyph, bytes) and hasattr(glyph, 'removeHinting'):
        glyph.expand(fell['glyf'])
        glyph.removeHinting()

credit = fell['name'].getDebugName(0) + '\nDigits: ' + garamond['name'].getDebugName(0)
for record in list(fell['name'].names):
    fell['name'].removeNames(nameID=record.nameID)
for i, words in ((0, credit), (1, name), (2, 'Regular'), (3, name + ' 1'), (4, name), (5, 'Version 1.0'),
                 (6, name.replace(' ', '')), (13, 'SIL Open Font License, Version 1.1'), (14, 'https://openfontlicense.org')):
    fell['name'].setName(words, i, 3, 1, 0x409)
fell.save(out)
print(out, 'digits scaled', round(scale, 3))
