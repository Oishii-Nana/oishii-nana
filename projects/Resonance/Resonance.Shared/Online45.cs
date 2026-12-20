using System.Globalization;
namespace Resonance.Shared;
public static class Online45 {
 public static int? Parse(string value) =>
   int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out var n)&&n>=0?n:null;
}
