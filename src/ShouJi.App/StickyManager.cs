using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class StickyManager : IDisposable
    {
        private readonly ShouJiApplicationContext _app;
        private readonly Dictionary<string, StickyNoteForm> _forms =
            new Dictionary<string, StickyNoteForm>(StringComparer.Ordinal);
        private bool _syncing;
        private bool _disposed;

        public StickyManager(ShouJiApplicationContext app)
        {
            _app = app;
        }

        public void SyncFromStore()
        {
            if (_syncing || _disposed)
                return;
            _syncing = true;
            try
            {
                IList<Note> visibleNotes = _app.Notes.Query(null, NoteView.All);
                Dictionary<string, Note> wanted = new Dictionary<string, Note>(StringComparer.Ordinal);
                for (int i = 0; i < visibleNotes.Count; i++)
                {
                    Note n = visibleNotes[i];
                    if (n.IsPinned && !n.IsArchived)
                        wanted[n.Id] = n;
                }

                List<string> toRemove = new List<string>();
                foreach (KeyValuePair<string, StickyNoteForm> pair in _forms)
                {
                    if (!wanted.ContainsKey(pair.Key))
                        toRemove.Add(pair.Key);
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    StickyNoteForm old = _forms[toRemove[i]];
                    _forms.Remove(toRemove[i]);
                    old.CloseFromManager();
                }

                int cascadeIndex = 0;
                for (int i = 0; i < visibleNotes.Count; i++)
                {
                    Note note = visibleNotes[i];
                    if (!wanted.ContainsKey(note.Id))
                        continue;
                    StickyNoteForm form;
                    if (_forms.TryGetValue(note.Id, out form))
                    {
                        form.ApplyNote(note);
                    }
                    else
                    {
                        form = new StickyNoteForm(_app, note, this);
                        _forms[note.Id] = form;
                        RegisterFormEvents(note.Id, form);
                        ShowAndPosition(form, note, cascadeIndex);
                    }
                    cascadeIndex++;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void RegisterFormEvents(string id, StickyNoteForm form)
        {
            form.FormClosed += delegate
            {
                StickyNoteForm current;
                if (_forms.TryGetValue(id, out current) && object.ReferenceEquals(current, form))
                    _forms.Remove(id);
            };
        }

        private static bool IsOnAnyScreen(Rectangle bounds)
        {
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle intersection = Rectangle.Intersect(screens[i].WorkingArea, bounds);
                if (intersection.Width >= 80 && intersection.Height >= 50)
                    return true;
            }
            return false;
        }

        private void ShowAndPosition(StickyNoteForm form, Note note, int index)
        {
            form.Opacity = 0;
            form.Show();

            int x;
            int y;
            bool placed = false;
            if (note.StickyX.HasValue && note.StickyY.HasValue)
            {
                x = note.StickyX.Value;
                y = note.StickyY.Value;
                if (IsOnAnyScreen(new Rectangle(x, y, form.Width, form.Height)))
                    placed = true;
                else
                {
                    x = 0;
                    y = 0;
                }
            }
            else
            {
                x = 0;
                y = 0;
            }

            if (!placed)
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                int offset = (index % 6) * 26;
                x = area.Right - form.Width - 24 - offset;
                y = area.Bottom - form.Height - 24 - offset;
                if (x < area.Left + 20)
                    x = area.Left + 20;
                if (y < area.Top + 20)
                    y = area.Top + 20;
            }

            form.Location = new Point(x, y);
            form.Opacity = 1;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            List<StickyNoteForm> forms = new List<StickyNoteForm>(_forms.Values);
            _forms.Clear();
            for (int i = 0; i < forms.Count; i++)
            {
                try { forms[i].CloseFromManager(); } catch { }
                try { forms[i].Dispose(); } catch { }
            }
        }
    }
}
