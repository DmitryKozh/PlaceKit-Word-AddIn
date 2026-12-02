using System;
using Word = Microsoft.Office.Interop.Word;

namespace PlaceKit.Interfaces
{
    public interface IWordHost
    {
        Word.Document ActiveDocument { get; }

        IntPtr MainWindowHandle { get; }

        // false when a program runs Word, perhaps without a window, and nobody would answer a dialog
        bool IsUserSession { get; }

        // true while Word shows a dialog of its own, such as its question about saving: its window is disabled then
        bool IsShowingDialog { get; }

        Word.Document NewDocument();
    }
}
