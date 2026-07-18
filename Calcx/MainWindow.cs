using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Jint;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Calcx;

internal class MainWindow : Window
{
    private readonly Engine _engine = new();
    public CalcCore CalcCore { get; } = new();
    private static string CacheFolder { get; } = Path.Combine(
     Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
     Assembly.GetExecutingAssembly().GetName().Name ?? "Calcx");

    private static string CachePath { get; } = Path.Combine(CacheFolder, "data.json");

    private ContextMenu _menu;

    private readonly ObservableValue<string> calcText = new();
    private readonly ObservableValue<string> message = new();
    private readonly ObservableValue<int> selectedIndex = new();

    private double _width;
    private double _height;
    private CalcItem? selectedItem => GetCalcItemByIndex(selectedIndex.Value);

    private readonly ListBox _listbox;
    public MainWindow()
    {
        using var rs = typeof(Program).Assembly.GetManifestResourceStream($"{nameof(Calcx)}.calc.ico")!;
        this.Icon = IconSource.FromStream(rs);

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        this.Title = $"计算器 广东森云V.{version?.Major}.{version?.Minor}";


        this.LoadData();

        this.Resizable(CalcCore.WindowWidth, CalcCore.WindowHeight);

        _menu ??= new ContextMenu();

        _menu.AddItem("获取结果", SetInputText);

        _menu.AddItem("删除选中项", () =>
        {
            if (selectedItem != null)
            {
                CalcCore.Items.Remove(selectedItem);
            }
        });
        _menu.AddSeparator();
        _menu.AddItem("取消/置顶 窗口", () =>
        {
            this.Topmost = !this.Topmost;
            CalcCore.IsTopmost = this.Topmost;
        });
        _menu.AddItem("显示/隐藏 代码框编辑器", () =>
        {
            CalcCore.ShowCodeInputObservable.Value = !CalcCore.ShowCodeInput;
        });
        _menu.AddSeparator();
        _menu.AddItem("退出", () =>
        {
            SaveData();
            this.Close();
        });
        _menu.AddItem("关于", () =>
        {
            MessageBox.Notify($"超级计算器 广东森云 V.{version?.Major}.{version?.Minor}", PromptIconKind.Info);
        });


        this.Content = new Grid().Rows("Auto,*,Auto,Auto").Spacing(3).Children(
            new TextBox().Placeholder("请输入公式 例:a+1或1+1")
            .GridPosition(0, 0)
            .BindText(calcText)
            .OnKeyDown(e =>
            {
                if (e.Key == Key.Enter)
                {
                    try
                    {
                        var code = CalcCore.CodeText;
                        _engine.Execute(code + "\r\n");
                        var result = _engine.Evaluate(calcText.Value).ToObject();
                        CalcCore.Items.Insert(0, new CalcItem { Text = calcText.Value, Value = Convert.ToDouble(result), IsError = false });
                        message.Value = "计算成功:" + result;
                    }
                    catch (Exception ex)
                    {
                        message.Value = ex.Message.Replace("\n", "").Replace("\r", "");
                        CalcCore.Items.Insert(0, new CalcItem { Text = calcText.Value, Value = 0, IsError = true });
                    }
                    SaveData();
                }
            }),
            new ListBox().Items(CalcCore.Items, it => it.ToString())
            .Ref(out _listbox)
            .GridPosition(1, 0)
            .ContextMenu(_menu)
            .OnMouseDown(e =>
            {
                if (_listbox.TryGetItemIndexAt(e, out int index))
                    selectedIndex.Value = index;
            })
            .OnMouseDoubleClick(e => SetInputText())
            .BindSelectedIndex(selectedIndex),
            new MultiLineTextBox().Placeholder("请输入代码 例:var a=1")
            .MaxHeight(200)
            .GridPosition(2, 0)
            .BindIsVisible(CalcCore.ShowCodeInputObservable)
            .BindText(CalcCore.CodeTextObservable),
            new Label().BindText(message).GridPosition(3, 0)
        );
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(CalcCore, CalcCoreJsonSerializerContext.Default.CalcCore);
        Directory.CreateDirectory(CacheFolder);
        File.WriteAllText(CachePath, json);
    }
    private void LoadData()
    {
        if (File.Exists(CachePath))
        {
            var json = File.ReadAllText(CachePath);
            var data = JsonSerializer.Deserialize(json, CalcCoreJsonSerializerContext.Default.CalcCore);
            if (data != null)
            {
                CalcCore.Items = data.Items;
                CalcCore.WindowWidth = Math.Max(data.WindowWidth, 330);
                CalcCore.WindowHeight = Math.Max(data.WindowHeight, 330);
                CalcCore.IsTopmost = data.IsTopmost;
                CalcCore.MaxInputHeight = data.MaxInputHeight;
                CalcCore.ShowCodeInput = data.ShowCodeInput;
                CalcCore.CodeText = data.CodeText;
            }
        }
    }

    private void SetInputText()
    {
        calcText.Value = selectedItem?.Value.ToString(CultureInfo.InvariantCulture) ?? "";
        message.Value = "获取结果：" + calcText.Value;
    }

    private CalcItem? GetCalcItemByIndex(int index)
    {
        if (index >= 0 && index < CalcCore.Items.Count)
        {
            return CalcCore.Items[index];
        }
        return null;
    }
}
