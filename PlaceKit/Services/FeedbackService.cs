using System;
using System.Diagnostics;
using PlaceKit.Interfaces;
using PlaceKit.Models;
using PlaceKit.ViewModels;

namespace PlaceKit.Services
{
    // Counts distinct documents by the id each one keeps (DocumentIdentity), so filling one again, saving it
    // under another name or reopening it after Word restarts doesn't count twice. Only those ids are stored.
    public sealed class FeedbackService : IFeedbackService
    {
        public const int DocumentsBeforeInvitation = 5;

        readonly ISettingsService _settings;
        readonly IDialogService _dialogs;
        readonly Func<FeedbackInvitationViewModel> _createInvitation;
        bool _invitationWaiting;

        public FeedbackService(ISettingsService settings, IDialogService dialogs, Func<FeedbackInvitationViewModel> createInvitation)
        {
            _settings = settings;
            _dialogs = dialogs;
            _createInvitation = createInvitation;
        }

        // The values are saved by now: a problem here must not turn that into an error.
        public void RecordFill(IPlaceholderDocument document)
        {
            try
            {
                Record(document);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("PlaceKit: the filled document was not counted: {0}", ex.Message);
            }
        }

        void Record(IPlaceholderDocument document)
        {
            PlaceKitSettings settings = _settings.Load();
            if (settings.FeedbackInvitationShown || document.IsFromGuide)
            {
                return;
            }

            // Once enough documents are counted, nothing more is added to documents or settings.
            if (settings.FilledDocuments.Count < DocumentsBeforeInvitation)
            {
                string id = document.GetOrCreateId();
                if (!settings.FilledDocuments.Contains(id))
                {
                    settings.FilledDocuments.Add(id);
                    _settings.Save(settings);
                }
            }

            // Also when Word closed before a waiting invitation could show: the next fill shows it.
            if (settings.FilledDocuments.Count >= DocumentsBeforeInvitation)
            {
                Invite();
            }
        }

        void Invite()
        {
            if (_invitationWaiting)
            {
                return;
            }

            _invitationWaiting = true;
            _dialogs.ShowWhenIdle(_createInvitation(), MarkShown);
        }

        // Saved before the window opens, so it never opens twice. The ids are no longer needed.
        void MarkShown()
        {
            PlaceKitSettings settings = _settings.Load();
            settings.FeedbackInvitationShown = true;
            settings.FilledDocuments.Clear();
            _settings.Save(settings);
        }
    }
}
