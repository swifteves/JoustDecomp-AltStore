using UIKit;
using Foundation;

// Also support simctl spawn when SpringBoard cannot present a window.
if (Environment.GetEnvironmentVariable("TRANSITIONS_DATA") is { } testData)
{
    string scenario = Environment.GetEnvironmentVariable("TRANSITIONS_MODE");
    var scratch = Directory.CreateTempSubdirectory("campaign-");
    try
    {
        Campaign.Run(testData, scratch.FullName, scenario, line =>
            Console.WriteLine($"TEST {GC.GetTotalMemory(false) / 1048576} MiB managed | {line}"));
        Console.WriteLine("TEST PASS " + scenario);
    }
    finally { scratch.Delete(true); }
    return;
}

UIApplication.Main(args, null, typeof(TestApp));

[Register("TestApp")]
class TestApp : UIApplicationDelegate { }

[Register("TestScene")]
class TestScene : UIWindowSceneDelegate
{
    public override UIWindow Window { get; set; }
    public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions options)
    {
        var screen = new UILabel { Lines = 0, TextAlignment = UITextAlignment.Center,
            BackgroundColor = UIColor.SystemBackground, Text = "Loading transition tests…" };
        Window = new UIWindow((UIWindowScene)scene) { RootViewController = new UIViewController { View = screen } };
        Window.MakeKeyAndVisible();
        var root = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var mode = NSProcessInfo.ProcessInfo.Arguments.Last();
        Task.Run(() =>
        {
            using var output = new StreamWriter(Path.Combine(root, "result.log")) { AutoFlush = true };
            void Log(string line)
            {
                output.WriteLine($"{DateTime.UtcNow:HH:mm:ss} {GC.GetTotalMemory(false) / 1048576} MiB managed | {line}");
                BeginInvokeOnMainThread(() => screen.Text = line);
            }
            try
            {
                var scratch = Directory.CreateTempSubdirectory("campaign-");
                try { Campaign.Run(root, scratch.FullName, mode, Log); }
                finally { scratch.Delete(true); }
                Log("PASS " + mode);
            }
            catch (Exception e) { Log("FAIL " + mode + " " + e); }
        });
    }
}
