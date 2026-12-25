using Bluent.UI.Components;
using Bluent.UI.Services.Abstractions;

namespace Bluent.PuyaStudio.Services;

public static class ToastExtensions
{
    public static void ShowSuccess(this IToastService toast, string title, string message)
        => _ = toast.ShowAsync(title, c => c.SetMessage(message).SetIntend(ToastIntend.Success));

    public static void ShowWarning(this IToastService toast, string title, string message)
        => _ = toast.ShowAsync(title, c => c.SetMessage(message).SetIntend(ToastIntend.Warning));

    public static void ShowInfo(this IToastService toast, string title, string message)
        => _ = toast.ShowAsync(title, c => c.SetMessage(message).SetIntend(ToastIntend.Info));
}
