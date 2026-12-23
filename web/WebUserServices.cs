using System;
using System.Runtime.InteropServices.JavaScript;
using ZXMAK2.Host.Entities;
using ZXMAK2.Host.Interfaces;

namespace Kozynax.Web
{
    internal static partial class BrowserDialog
    {
        [JSImport("confirmText", "main.js")]
        internal static partial bool Confirm(string text);

        [JSImport("promptText", "main.js")]
        internal static partial string Prompt(string text, string value);

        [JSImport("setStatus", "main.js")]
        internal static partial void SetStatus(string text);
    }

    internal sealed class WebUserMessage : IUserMessage
    {
        public void ErrorDetails(Exception ex) => Show(ex?.ToString() ?? "Unknown error");
        public void Error(Exception ex) => Show(ex?.Message ?? "Unknown error");
        public void Error(string fmt, params object[] args) => Show(string.Format(fmt, args));
        public void Warning(Exception ex) => Show(ex?.Message ?? "Unknown warning");
        public void Warning(string fmt, params object[] args) => Show(string.Format(fmt, args));
        public void Info(string fmt, params object[] args) => Show(string.Format(fmt, args));

        private static void Show(string message)
        {
            Console.Error.WriteLine(message);
            BrowserDialog.SetStatus(message);
        }
    }

    internal sealed class WebUserQuery : IUserQuery
    {
        public DlgResult Show(string message, string caption, DlgButtonSet buttonSet, DlgIcon icon)
        {
            var text = string.IsNullOrEmpty(caption) ? message : caption + "\n\n" + message;
            switch (buttonSet)
            {
                case DlgButtonSet.YesNo:
                case DlgButtonSet.YesNoCancel:
                case DlgButtonSet.OKCancel:
                case DlgButtonSet.RetryCancel:
                    return BrowserDialog.Confirm(text) ? YesOrOk(buttonSet) : NoOrCancel(buttonSet);
                default:
                    BrowserDialog.Confirm(text);
                    return DlgResult.OK;
            }
        }

        public object ObjectSelector(object[] objArray, string caption)
        {
            if (objArray == null || objArray.Length == 0)
                return null;
            if (objArray.Length == 1)
                return objArray[0];

            var lines = caption ?? "Choose a file";
            for (var i = 0; i < objArray.Length; i++)
                lines += "\n" + (i + 1) + ". " + objArray[i];
            var answer = BrowserDialog.Prompt(lines, "1");
            if (int.TryParse(answer, out var index) && index >= 1 && index <= objArray.Length)
                return objArray[index - 1];
            return null;
        }

        public bool QueryText(string caption, string text, ref string value)
        {
            var answer = BrowserDialog.Prompt((caption ?? "") + "\n" + (text ?? ""), value ?? "");
            if (answer == null)
                return false;
            value = answer;
            return true;
        }

        public bool QueryValue(string caption, string text, string format, ref int value, int min, int max)
        {
            var answer = BrowserDialog.Prompt((caption ?? "") + "\n" + (text ?? ""), value.ToString());
            if (!int.TryParse(answer, out var parsed))
                return false;
            if (parsed < min) parsed = min;
            if (parsed > max) parsed = max;
            value = parsed;
            return true;
        }

        private static DlgResult YesOrOk(DlgButtonSet buttonSet)
            => buttonSet == DlgButtonSet.OKCancel || buttonSet == DlgButtonSet.RetryCancel
                ? DlgResult.OK
                : DlgResult.Yes;

        private static DlgResult NoOrCancel(DlgButtonSet buttonSet)
            => buttonSet == DlgButtonSet.OKCancel || buttonSet == DlgButtonSet.RetryCancel
                ? DlgResult.Cancel
                : DlgResult.No;
    }
}
