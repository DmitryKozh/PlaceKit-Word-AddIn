using System;
using System.Windows.Input;
using PlaceKit.Interfaces;
using PlaceKit.Models;
using PlaceKit.Tools;

namespace PlaceKit.ViewModels
{
    // Shown once, after the fifth document the user fills (FeedbackService). It doesn't block Word,
    // and the browser opens only when the user clicks Share feedback.
    public sealed class FeedbackInvitationViewModel : DialogViewModelBase
    {
        public FeedbackInvitationViewModel(ProductInfo product, IUrlLauncher urlLauncher)
            : base(product.Name)
        {
            FeedbackForm = product.FeedbackForm;
            ShareCommand = new RelayCommand(() =>
            {
                urlLauncher.Open(product.FeedbackForm);
                Close(true);
            });
            DismissCommand = new RelayCommand(() => Close(false));
        }

        public Uri FeedbackForm { get; }

        public ICommand ShareCommand { get; }

        public ICommand DismissCommand { get; }
    }
}
