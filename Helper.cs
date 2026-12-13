using System.Diagnostics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Silk.NET.Core;
namespace BreadEngine
{
    public static class Helper
    {
        public static readonly float PI = 3.1415926535897932384626433832795028841971693993751058209749445923078f;
        public static Stopwatch stopwatch = new Stopwatch();

        public static void InitHelper()
        {
            stopwatch.Start();
        }

        public static void WriteLog(string? value = "", ConsoleColor color = ConsoleColor.Green)
        {
            TimeSpan ts = stopwatch.Elapsed;
            Console.ForegroundColor = color;
            Console.WriteLine($"[{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}.{ts.Milliseconds:D3}]: {value}");
            Console.ResetColor();
        }
        
        public static void ThrowException(string? value = "")
        {
            WriteLog($"Exception: {value}", ConsoleColor.Red);
            Console.ResetColor();
            throw new Exception(value);
        }

        public static double GetFPS(double deltaTime)
        {
            return 1.0 / deltaTime;
        }

        public static string BoolToString(bool value)
        {
            if (value) return "true";
            else return "false";
        }

        public static RawImage[] LoadIcon(string path)
        {
            Image<Rgba32> image = Image.Load<Rgba32>(path);
            byte[] pixels = new byte[image.Width * image.Height * 4];
            image.CopyPixelDataTo(pixels);
            RawImage raw = new RawImage(image.Width, image.Height, pixels.AsMemory());
            return new RawImage[] { raw };
        }

        public static float DegreesToRadians(float angle)
        {
            return angle * PI / 180f;
        }
    }
}
