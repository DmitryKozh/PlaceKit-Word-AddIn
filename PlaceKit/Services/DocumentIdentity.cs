using System;
using System.Linq;
using Word = Microsoft.Office.Interop.Word;

namespace PlaceKit.Services
{
    // A random id in a document variable. Word saves variables with the document and Save As keeps them,
    // so a document counts once however often it is filled, renamed or reopened. The id says nothing about the document.
    public static class DocumentIdentity
    {
        public const string Variable = "PlaceKitDocumentId";

        public static bool IsValid(string id) => Guid.TryParseExact(id, "N", out _);

        public static string GetOrCreate(Word.Document document)
        {
            Word.Variable existing = document.Variables.Cast<Word.Variable>().FirstOrDefault(variable => variable.Name == Variable);
            if (existing != null && IsValid(existing.Value))
            {
                return existing.Value;
            }

            string id = Guid.NewGuid().ToString("N");
            if (existing != null)
            {
                existing.Value = id;
            }
            else
            {
                document.Variables.Add(Variable, id);
            }

            return id;
        }

        public static void Remove(Word.Document document)
        {
            document.Variables.Cast<Word.Variable>().FirstOrDefault(variable => variable.Name == Variable)?.Delete();
        }
    }
}
