namespace PlaceKit.Interfaces
{
    // Asks once for feedback, after the user has filled their fifth document.
    public interface IFeedbackService
    {
        // After a save that wrote at least one value into the document.
        void RecordFill(IPlaceholderDocument document);
    }
}
