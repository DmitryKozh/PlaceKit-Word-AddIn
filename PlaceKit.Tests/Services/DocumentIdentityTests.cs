using System;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlaceKit.Models;
using PlaceKit.Services;
using Word = Microsoft.Office.Interop.Word;

namespace PlaceKit.Tests.Services
{
    [TestClass]
    [TestCategory(WordInstance.Category)]
    public class DocumentIdentityTests
    {
        readonly string _folder = Path.Combine(Path.GetTempPath(), "PlaceKit.Tests", Guid.NewGuid().ToString("N"));

        [TestInitialize]
        public void CreateFolder() => Directory.CreateDirectory(_folder);

        [TestCleanup]
        public void CloseDocuments()
        {
            WordInstance.CloseDocuments();
            Directory.Delete(_folder, true);
        }

        [TestMethod]
        public void TheId_IsRandomAndStaysTheSame()
        {
            Word.Document document = WordInstance.NewDocument("Dear {{Customer}},");

            string id = DocumentIdentity.GetOrCreate(document);

            Assert.IsTrue(DocumentIdentity.IsValid(id));
            Assert.AreEqual(id, DocumentIdentity.GetOrCreate(document));
            Assert.AreNotEqual(id, DocumentIdentity.GetOrCreate(WordInstance.NewDocument("Dear {{Customer}},")));
        }

        // Save As, closing and opening again, as after Word restarts: still the same document.
        [TestMethod]
        public void TheId_SurvivesSaveAsAndReopening()
        {
            Word.Document document = WordInstance.NewDocument("Dear {{Customer}},");
            string id = DocumentIdentity.GetOrCreate(document);
            document.SaveAs2(Path.Combine(_folder, "Offer.docx"));
            string copy = Path.Combine(_folder, "Offer for Contoso.docx");
            document.SaveAs2(copy);
            ((Word._Document)document).Close(Word.WdSaveOptions.wdDoNotSaveChanges);

            Word.Document reopened = WordInstance.Application.Documents.Open(copy);

            Assert.AreEqual(id, DocumentIdentity.GetOrCreate(reopened));
        }

        [TestMethod]
        public void TheId_IsNotAnUndoStep()
        {
            Word.Document document = WordInstance.NewDocument("Dear {{Customer}},");
            document.UndoClear();

            DocumentIdentity.GetOrCreate(document);

            Assert.IsFalse(document.Undo(1), "Ctrl+Z after a save still undoes the values");
        }

        [TestMethod]
        public void AnInvalidId_IsReplaced()
        {
            Word.Document document = WordInstance.NewDocument("Dear {{Customer}},");
            document.Variables.Add(DocumentIdentity.Variable, "Offer.docx");

            string id = DocumentIdentity.GetOrCreate(document);

            Assert.IsTrue(DocumentIdentity.IsValid(id));
            Assert.AreEqual(id, document.Variables.Cast<Word.Variable>().Single().Value);
        }

        // Nothing of PlaceKit stays in a finalized document.
        [TestMethod]
        public void Finalize_RemovesTheId()
        {
            var service = new PlaceholderService();
            Word.Document document = WordInstance.NewDocument("Dear {{Customer}},");
            service.CreatePlaceholders(document, PlaceholderPattern.Default, new ProgressRecorder(), CancellationToken.None);
            DocumentIdentity.GetOrCreate(document);

            service.FinalizePlaceholders(document, PlaceholderPattern.Default, EmptyPlaceholderAction.KeepMarkers, new ProgressRecorder(), CancellationToken.None);

            Assert.AreEqual(0, document.Variables.Count);
        }
    }
}
