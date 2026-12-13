using Silk.NET.Windowing;
using Silk.NET.Maths;
using Silk.NET.Input;

using BreadEngine.Vulkan;
using BreadEngine.Graphics;
using BreadEngine.MainGame;

namespace BreadEngine
{
    public class Program
    {
        public static string[] appArgs;

        public static IWindow window;
        public static WindowOptions winOptions = WindowOptions.Default with
        {
            Size = new Vector2D<int>(1250, 750),
            Title = "BreadEngine",
            API = GraphicsAPI.DefaultVulkan
        };

        public static double globalDeltaTime;

        public static IKeyboard keyboard;
        public static IMouse mouse;

        public static Random random = new Random();

        public static OverworldScene overworldScene = new OverworldScene();

        public static void Main(string[] args)
        {
            appArgs = args;
            Helper.InitHelper();
            window = Window.Create(winOptions);
            window.Load += OnLoad;
            window.Update += OnUpdate;
            window.Render += OnRender;
            window.Closing += OnClose;
            window.Run();
        }

        public static void OnLoad()
        {
            Helper.WriteLog("Loading game...");
            window.SetWindowIcon(Helper.LoadIcon("Textures/BreadEngine.png"));

            IInputContext input = window.CreateInput();
            keyboard = input.Keyboards[0];
            mouse = input.Mice[0];
            mouse.Cursor.CursorMode = CursorMode.Disabled;

            VulkanManager.InitVulkan();
            overworldScene.Load();
            overworldScene.Update();
            GraphicsPipeline.InitGraphicsPipeline();
            overworldScene.LoadCompute();

            Helper.WriteLog("Initializing Phase completed, now rendering...");
        }

        public static void OnUpdate(double deltaTime)
        {
            globalDeltaTime = deltaTime;
            overworldScene.Update();
        }

        public static void OnRender(double deltaTime)
        {
            Helper.WriteLog($"FPS: {(float)1 / deltaTime}");
            overworldScene.Render();
            GraphicsPipeline.DrawFrame();
        }

        public static void OnClose()
        {
            Helper.WriteLog("Closing the game...");
            GraphicsPipeline.CleanUpGraphicsPipeline();
            VulkanManager.CleanUpVulkan();
            Console.ResetColor();
        }
    }
}
