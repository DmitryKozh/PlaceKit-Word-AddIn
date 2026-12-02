using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlaceKit.Services;
using PlaceKit.Tests.Fakes;
using PlaceKit.ViewModels;

namespace PlaceKit.Tests.Services
{
    [TestClass]
    public class FeedbackServiceTests
    {
        readonly MemorySettings _settings = new MemorySettings();
        readonly FakeDialogs _dialogs = new FakeDialogs();
        readonly FakeUrlLauncher _launcher = new FakeUrlLauncher();

        // A new service on the same settings is PlaceKit after Word restarts.
        FeedbackService Start() =>
            new FeedbackService(_settings, _dialogs, () => new FeedbackInvitationViewModel(TestProduct.Create(), _launcher));

        void Fill(FeedbackService feedback, int documents)
        {
            for (int i = 0; i < documents; i++)
            {
                feedback.RecordFill(new FakeDocument());
            }
        }

        [TestMethod]
        public void FourDocuments_NoInvitation()
        {
            FeedbackService feedback = Start();

            Fill(feedback, 4);

            Assert.AreEqual(0, _dialogs.Waiting.Count);
            Assert.AreEqual(4, _settings.Current.FilledDocuments.Count);
        }

        [TestMethod]
        public void TheFifthDocument_InvitesOnceWordIsIdle()
        {
            FeedbackService feedback = Start();
            Fill(feedback, 4);

            feedback.RecordFill(new FakeDocument());

            Assert.IsInstanceOfType(_dialogs.Waiting.Single().ViewModel, typeof(FeedbackInvitationViewModel));
            Assert.IsFalse(_settings.Current.FeedbackInvitationShown, "not shown yet");
            Assert.AreEqual(0, _dialogs.Shown.Count, "never a modal dialog");

            _dialogs.ShowWaiting();

            Assert.AreEqual(1, _dialogs.ShownWhenIdle.Count);
            Assert.IsTrue(_settings.Current.FeedbackInvitationShown);
            Assert.AreEqual(0, _settings.Current.FilledDocuments.Count, "the ids aren't needed any more");
        }

        [TestMethod]
        public void TheSameDocument_CountsOnce_AlsoAfterARestart()
        {
            var document = new FakeDocument();
            FeedbackService feedback = Start();
            feedback.RecordFill(document);
            feedback.RecordFill(document);

            Start().RecordFill(document);

            Assert.AreEqual(document.Id, _settings.Current.FilledDocuments.Single());
        }

        [TestMethod]
        public void TheCount_SurvivesARestart()
        {
            Fill(Start(), 3);

            FeedbackService restarted = Start();
            Fill(restarted, 1);
            Assert.AreEqual(0, _dialogs.Waiting.Count);

            Fill(restarted, 1);
            Assert.AreEqual(1, _dialogs.Waiting.Count);
        }

        [TestMethod]
        public void LaterFills_DoNotInviteAgain()
        {
            FeedbackService feedback = Start();
            Fill(feedback, 5);
            Fill(feedback, 1);
            Assert.AreEqual(1, _dialogs.Waiting.Count, "one invitation, however many fills while it waits");

            _dialogs.ShowWaiting();
            Fill(feedback, 3);
            Fill(Start(), 5);

            Assert.AreEqual(0, _dialogs.Waiting.Count);
            Assert.AreEqual(1, _dialogs.ShownWhenIdle.Count);
            Assert.AreEqual(0, _settings.Current.FilledDocuments.Count, "nothing is stored once it was shown");
        }

        // Word closed before the invitation could open: the next fill brings it back, without adding an id.
        [TestMethod]
        public void AnInvitationNeverShown_WaitsForTheNextFill()
        {
            Fill(Start(), 5);
            _dialogs.Waiting.Clear();

            FeedbackService restarted = Start();
            var document = new FakeDocument();
            restarted.RecordFill(document);

            Assert.AreEqual(1, _dialogs.Waiting.Count);
            Assert.AreEqual(0, document.IdRequests);
            Assert.AreEqual(5, _settings.Current.FilledDocuments.Count);
        }

        [TestMethod]
        public void TheGuide_DoesNotCount()
        {
            FeedbackService feedback = Start();
            Fill(feedback, 4);
            var guide = new FakeDocument { IsFromGuide = true };

            feedback.RecordFill(guide);

            Assert.AreEqual(0, guide.IdRequests, "no id written into the sample");
            Assert.AreEqual(4, _settings.Current.FilledDocuments.Count);
            Assert.AreEqual(0, _dialogs.Waiting.Count);
        }

        [TestMethod]
        public void Problems_AreNotErrors()
        {
            FeedbackService feedback = Start();

            feedback.RecordFill(new FailingDocument());

            Assert.AreEqual(0, _settings.Current.FilledDocuments.Count);
            Assert.AreEqual(0, _dialogs.Messages.Count);
        }

        [TestMethod]
        public void OnlyRandomIds_AreStored()
        {
            Fill(Start(), 2);

            Assert.IsTrue(_settings.Current.FilledDocuments.All(DocumentIdentity.IsValid));
            Assert.IsFalse(_settings.Current.FilledDocuments.Any(id => id.Contains("Offer")));
        }

        [TestMethod]
        public void Invitation_ShareOpensTheFeedbackForm()
        {
            var invitation = new FeedbackInvitationViewModel(TestProduct.Create(), _launcher);
            bool? result = null;
            invitation.CloseRequested += (sender, e) => result = e.DialogResult;

            invitation.ShareCommand.Execute(null);

            Assert.AreEqual("PlaceKit", invitation.Title);
            Assert.AreEqual("https://boringjob.work/placekit/feedback/", _launcher.Opened.Single().AbsoluteUri);
            Assert.AreEqual(true, result);
        }

        [TestMethod]
        public void Invitation_DismissOpensNothing()
        {
            var invitation = new FeedbackInvitationViewModel(TestProduct.Create(), _launcher);
            bool? result = null;
            invitation.CloseRequested += (sender, e) => result = e.DialogResult;

            invitation.DismissCommand.Execute(null);

            Assert.AreEqual(0, _launcher.Opened.Count);
            Assert.AreEqual(false, result);
        }
    }
}
