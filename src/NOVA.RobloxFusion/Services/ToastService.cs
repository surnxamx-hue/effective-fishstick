using System;

namespace NOVA.RobloxFusion.Services
{
    public enum ToastType { Info, Success, Warning, Error }

    public class ToastMessage
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public ToastType Type { get; set; } = ToastType.Info;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }

    public interface IToastService
    {
        event EventHandler<ToastMessage>? ToastRequested;
        void Show(string title, string message, ToastType type = ToastType.Info);
        void Success(string message);
        void Error(string message);
        void Warning(string message);
        void Info(string message);
    }

    public class ToastService : IToastService
    {
        public event EventHandler<ToastMessage>? ToastRequested;

        public void Show(string title, string message, ToastType type = ToastType.Info)
        {
            ToastRequested?.Invoke(this, new ToastMessage { Title = title, Message = message, Type = type });
        }

        public void Success(string message) => Show("Success", message, ToastType.Success);
        public void Error(string message) => Show("Error", message, ToastType.Error);
        public void Warning(string message) => Show("Warning", message, ToastType.Warning);
        public void Info(string message) => Show("Info", message, ToastType.Info);
    }
}
