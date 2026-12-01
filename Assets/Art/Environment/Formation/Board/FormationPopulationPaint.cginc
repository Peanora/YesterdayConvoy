#ifndef FORMATION_POPULATION_PAINT_INCLUDED
#define FORMATION_POPULATION_PAINT_INCLUDED

sampler2D _PopulationPaintAtlas;
fixed4 _PopulationPaintPigment;
float4 _PopulationPaintRect, _PopulationPaintGridOrigin;
float _PopulationPaintCount, _PopulationPaintGlyphs[6];
float4 _PopulationPaintOldRect, _PopulationPaintSweep, _PopulationPaintArrow;
float _PopulationPaintOldCount, _PopulationPaintOldGlyphs[6];

fixed PopulationGlyphCoverage(float2 world, float4 rect, float count, bool previous)
{
    float2 mark = (world - rect.xy) / rect.zw;
    if (any(mark < 0) || any(mark >= 1)) return 0;
    float slot = mark.x * count;
    int index = min((int)slot, (int)count - 1);
    int glyph = (int)(previous ? _PopulationPaintOldGlyphs[index] : _PopulationPaintGlyphs[index]);
    float2 atlasCell = float2(glyph % 4, 3 - glyph / 4);
    float2 atlasUv = (atlasCell + float2(frac(slot), mark.y)) * .25;
    return tex2D(_PopulationPaintAtlas, atlasUv).r;
}

fixed3 ApplyPopulationPaint(float2 world, float upNormal, fixed3 stone)
{
    if (_PopulationPaintRect.z <= 0) return stone;
    fixed coverage = PopulationGlyphCoverage(world, _PopulationPaintRect, _PopulationPaintCount, false);
    float frontDistance = _PopulationPaintSweep.x - (world.x + (_PopulationPaintSweep.w - world.y) * .21);
    if (_PopulationPaintOldRect.z > 0)
    {
        fixed oldCoverage = PopulationGlyphCoverage(world, _PopulationPaintOldRect, _PopulationPaintOldCount, true);
        coverage = lerp(oldCoverage, coverage, smoothstep(-.18, .13, frontDistance));
    }

    // Keep the grooves dark and the paint on the top faces of the original tiles.
    float2 edge = .5 - abs(frac(world - _PopulationPaintGridOrigin.xy) - .5);
    fixed surfaceMask = smoothstep(.016, .042, min(edge.x, edge.y)) * smoothstep(.65, .93, upNormal);

    fixed grain = dot(stone, fixed3(.30, .59, .11));
    fixed3 pigment = _PopulationPaintPigment.rgb * (.80 + .23 * grain);
    if (_PopulationPaintSweep.z > 0)
    {
        float distance = frontDistance / .40;
        fixed crest = exp(-distance * distance) * _PopulationPaintSweep.y * .93;
        fixed wake = smoothstep(0, .54, frontDistance) * _PopulationPaintSweep.z * .66;
        pigment = lerp(pigment, fixed3(.52, .84, .76) * (.87 + .17 * grain), max(crest, wake));
    }
    fixed3 painted = lerp(stone, pigment, coverage * surfaceMask * (.86 + .10 * grain));
    if (_PopulationPaintArrow.w > 0)
    {
        float2 arrow = (world - _PopulationPaintArrow.xy) / float2(.61, .77) + .5;
        if (all(arrow >= 0) && all(arrow < 1))
        {
            fixed rise = 1 - smoothstep(_PopulationPaintArrow.z - .035, _PopulationPaintArrow.z + .015, arrow.y);
            fixed arrowInk = tex2D(_PopulationPaintAtlas, arrow * .25).r * rise;
            fixed3 arrowPigment = fixed3(.59, .88, .79) * (.87 + .17 * grain);
            painted = lerp(painted, arrowPigment, arrowInk * surfaceMask * _PopulationPaintArrow.w);
        }
    }
    return painted;
}

#endif
