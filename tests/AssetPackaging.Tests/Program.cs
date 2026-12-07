using MellstroynostGame.Language;

var assembly = typeof(CyrillicFont).Assembly;
using var font = assembly.GetManifestResourceStream("MellstroynostGame.Assets.Fonts.DejaVuSans.ttf");
using var license = assembly.GetManifestResourceStream("MellstroynostGame.Assets.Fonts.DejaVuSans-LICENSE.txt");
if (font == null || font.Length < 100_000 || license == null || license.Length == 0)
{
    Console.Error.WriteLine("FAIL: bundled font or its license is missing");
    return 1;
}
Console.WriteLine("Bundled font and license are present.");
return 0;
