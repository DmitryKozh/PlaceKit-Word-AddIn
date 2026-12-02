using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;
using PlaceKit.Models;
using PlaceKit.Services;

namespace PlaceKit.Tests.Services
{
    // Uses a throwaway key, never the user's real settings.
    [TestClass]
    public class RegistrySettingsServiceTests
    {
        const string TestRoot = @"Software\BoringJob\PlaceKit.Tests";

        string _keyPath;
        RegistrySettingsService _store;

        [TestInitialize]
        public void CreateStore()
        {
            _keyPath = TestRoot + @"\" + Guid.NewGuid().ToString("N");
            _store = new RegistrySettingsService(_keyPath);
        }

        [TestCleanup]
        public void DeleteKey() => Registry.CurrentUser.DeleteSubKeyTree(TestRoot, false);

        [TestMethod]
        public void Load_ReturnsDefaultsWhenNothingIsStored()
        {
            PlaceKitSettings settings = _store.Load();

            Assert.AreEqual("{{", settings.OpeningMarker);
            Assert.AreEqual("}}", settings.ClosingMarker);
            Assert.IsTrue(settings.ShowCreateSummary);
            Assert.IsFalse(settings.OpenEditorAfterCreate);
            Assert.AreEqual(EditorPlacement.SidePanel, settings.EditorPlacement);
            Assert.IsTrue(settings.AskAboutEmptyPlaceholders);
            Assert.AreEqual(EmptyPlaceholderAction.KeepMarkers, settings.EmptyPlaceholderAction);
            Assert.IsTrue(settings.CheckForUpdates);
            Assert.AreEqual(0, settings.FilledDocuments.Count);
            Assert.IsFalse(settings.FeedbackInvitationShown);
        }

        [TestMethod]
        public void SaveAndLoad_RoundTrip()
        {
            _store.Save(new PlaceKitSettings
            {
                OpeningMarker = "[[",
                ClosingMarker = "]]",
                ShowCreateSummary = false,
                OpenEditorAfterCreate = true,
                EditorPlacement = EditorPlacement.Window,
                AskAboutEmptyPlaceholders = false,
                EmptyPlaceholderAction = EmptyPlaceholderAction.Delete,
                AiProvider = AiProvider.OpenAI,
                DetectNote = "Only names,\nin English",
                CheckForUpdates = false,
                WelcomeShown = true,
                FilledDocuments = { "0f8fad5bd9cb469fa16570867728950e", "7c9e6679742540de944be07fc1f90ae7" },
                FeedbackInvitationShown = true,
            });

            PlaceKitSettings loaded = _store.Load();

            Assert.AreEqual("[[", loaded.OpeningMarker);
            Assert.AreEqual("]]", loaded.ClosingMarker);
            Assert.IsFalse(loaded.ShowCreateSummary);
            Assert.IsTrue(loaded.OpenEditorAfterCreate);
            Assert.AreEqual(EditorPlacement.Window, loaded.EditorPlacement);
            Assert.IsFalse(loaded.AskAboutEmptyPlaceholders);
            Assert.AreEqual(EmptyPlaceholderAction.Delete, loaded.EmptyPlaceholderAction);
            Assert.AreEqual(AiProvider.OpenAI, loaded.AiProvider);
            Assert.AreEqual("Only names,\nin English", loaded.DetectNote);
            Assert.IsFalse(loaded.CheckForUpdates);
            Assert.IsTrue(loaded.WelcomeShown);
            CollectionAssert.AreEqual(new[] { "0f8fad5bd9cb469fa16570867728950e", "7c9e6679742540de944be07fc1f90ae7" }, loaded.FilledDocuments);
            Assert.IsTrue(loaded.FeedbackInvitationShown);
        }

        // Settings from a version that didn't count fills: that user starts at zero, like a new one.
        [TestMethod]
        public void Load_SettingsOfAnOlderVersion_StartTheCountAtZero()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("AiProvider", "OpenAI");
            }

            PlaceKitSettings settings = _store.Load();

            Assert.AreEqual(0, settings.FilledDocuments.Count);
            Assert.IsFalse(settings.FeedbackInvitationShown);
        }

        [TestMethod]
        public void Load_KeepsOnlyDistinctRandomIds()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("FilledDocuments", new[] { "0f8fad5bd9cb469fa16570867728950e", "Offer.docx", "", "0f8fad5bd9cb469fa16570867728950e" }, RegistryValueKind.MultiString);
            }

            CollectionAssert.AreEqual(new[] { "0f8fad5bd9cb469fa16570867728950e" }, _store.Load().FilledDocuments);
        }

        [TestMethod]
        public void Load_IgnoresFilledDocumentsOfTheWrongKind()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("FilledDocuments", "0f8fad5bd9cb469fa16570867728950e", RegistryValueKind.String);
            }

            Assert.AreEqual(0, _store.Load().FilledDocuments.Count);
        }

        // Settings from a version without the welcome: that user knows PlaceKit already.
        [TestMethod]
        public void Load_SettingsOfAnOlderVersion_CountTheWelcomeAsShown()
        {
            Assert.IsFalse(_store.Load().WelcomeShown, "nothing stored: a new user");

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("AiProvider", "OpenAI");
            }

            Assert.IsTrue(_store.Load().WelcomeShown);
        }

        [TestMethod]
        public void Save_StoresThePlacementByName()
        {
            _store.Save(new PlaceKitSettings { EditorPlacement = EditorPlacement.Window });

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(_keyPath))
            {
                Assert.AreEqual("Window", key.GetValue("EditorPlacement"));
            }
        }

        [TestMethod]
        public void Load_FallsBackToDefaultsForInvalidValues()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("OpeningMarker", "has space");
                key.SetValue("ClosingMarker", "", RegistryValueKind.String);
                key.SetValue("ShowCreateSummary", "yes", RegistryValueKind.String);
                key.SetValue("EditorPlacement", "7");
                key.SetValue("EmptyPlaceholderAction", "Shred");
                key.SetValue("AiProvider", "Gemini");
                key.SetValue("DetectNote", 42, RegistryValueKind.DWord);
            }

            PlaceKitSettings settings = _store.Load();

            Assert.AreEqual("{{", settings.OpeningMarker);
            Assert.AreEqual("}}", settings.ClosingMarker);
            Assert.IsTrue(settings.ShowCreateSummary);
            Assert.AreEqual(EditorPlacement.SidePanel, settings.EditorPlacement);
            Assert.AreEqual(EmptyPlaceholderAction.KeepMarkers, settings.EmptyPlaceholderAction);
            Assert.AreEqual(AiProvider.Claude, settings.AiProvider);
            Assert.AreEqual("", settings.DetectNote);
        }

        [TestMethod]
        public void Location_IsTheFullKeyName()
        {
            Assert.AreEqual(@"HKEY_CURRENT_USER\Software\BoringJob\PlaceKit", new RegistrySettingsService().Location);
        }
    }
}
