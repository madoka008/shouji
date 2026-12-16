using System;

namespace ShouJi.Core
{
    public enum NoteView
    {
        All = 0,
        Pinned = 1,
        Archived = 2
    }

    public class Note
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public bool IsPinned { get; set; }
        public int? StickyX { get; set; }
        public int? StickyY { get; set; }
        public bool IsArchived { get; set; }
        public DateTime? RemindAtUtc { get; set; }
        public bool ReminderNotified { get; set; }

        public Note Clone()
        {
            Note copy = new Note();
            copy.Id = Id;
            copy.Text = Text;
            copy.CreatedAtUtc = CreatedAtUtc;
            copy.UpdatedAtUtc = UpdatedAtUtc;
            copy.IsPinned = IsPinned;
            copy.StickyX = StickyX;
            copy.StickyY = StickyY;
            copy.IsArchived = IsArchived;
            copy.RemindAtUtc = RemindAtUtc;
            copy.ReminderNotified = ReminderNotified;
            return copy;
        }
    }

    public class NoteStoreException : Exception
    {
        public NoteStoreException(string message) : base(message)
        {
        }

        public NoteStoreException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
