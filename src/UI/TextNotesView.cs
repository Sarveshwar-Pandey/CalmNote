using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CalmNote.Models;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// Dedicated Text Notes section with renameable subfolders, searchable note list,
    /// Notion-style distraction-free editor, and Save naming dialog with pre-selected default date.
    /// </summary>
    public class TextNotesView : UserControl
    {
        private readonly StorageService _storage;
        private readonly Action _onBack;
        private readonly Func<Window> _getOwnerWindow;
        private ThemePalette _theme;

        private string _selectedFolder;
        private string _currentNoteFilePath;
        private string _currentNoteTitle;
        private string _searchQuery = string.Empty;

        private StackPanel _foldersPanel;
        private StackPanel _notesListPanel;
        private TextBlock _editorHeaderTitle;
        private TextBlock _editorStatusText;
        private TextBox _editorBox;
        private TextBox _searchBox;
        private Button _saveBtn;
        private Button _saveAsBtn;

        public TextNotesView(StorageService storage, ThemePalette theme, Action onBack, Func<Window> getOwnerWindow)
        {
            _storage = storage;
            _theme = theme;
            _onBack = onBack;
            _getOwnerWindow = getOwnerWindow;

            var folders = _storage.GetFolders(false);
            _selectedFolder = folders.Count > 0 ? folders[0].Name : "General";

            BuildUi();
            RefreshFoldersAndNotes();
        }

        public void ApplyTheme(ThemePalette theme)
        {
            string draft = _editorBox != null ? _editorBox.Text : string.Empty;
            _theme = theme;
            BuildUi();
            if (_editorBox != null) _editorBox.Text = draft;
            RefreshFoldersAndNotes();
            UpdateEditorHeader();
        }

        private void BuildUi()
        {
            var root = new Grid { Background = _theme.Canvas };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(178) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(195) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // --- Column 0: Subfolders Sidebar ---
            var sidebar = new DockPanel
            {
                Background = _theme.Sidebar,
                LastChildFill = true
            };

            // Back button + section label
            var backRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(10, 12, 10, 10),
                Cursor = Cursors.Hand
            };
            backRow.Children.Add(UiFactory.CreateIcon(UiFactory.IconBack, 15, _theme.TextSecondary, 1.9));
            backRow.Children.Add(new TextBlock
            {
                Text = "Notes",
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            backRow.MouseLeftButtonUp += (s, e) => { if (_onBack != null) _onBack(); };
            DockPanel.SetDock(backRow, Dock.Top);
            sidebar.Children.Add(backRow);

            // Folders header + New Folder button
            var folderHeader = new DockPanel { Margin = new Thickness(12, 4, 8, 6) };
            var addFolderBtn = UiFactory.CreateIconButton(UiFactory.IconPlus, 14, _theme.TextSecondary, _theme.Hover, "New Subfolder", 24);
            addFolderBtn.Click += (s, e) => OnCreateFolder();
            DockPanel.SetDock(addFolderBtn, Dock.Right);
            folderHeader.Children.Add(addFolderBtn);
            folderHeader.Children.Add(new TextBlock
            {
                Text = "TEXT FOLDERS",
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(folderHeader, Dock.Top);
            sidebar.Children.Add(folderHeader);

            _foldersPanel = new StackPanel { Margin = new Thickness(6, 2, 6, 10) };
            var folderScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _foldersPanel
            };
            sidebar.Children.Add(folderScroll);

            Grid.SetColumn(sidebar, 0);
            root.Children.Add(sidebar);

            // Divider 1
            var div1 = new Border { Background = _theme.Border };
            Grid.SetColumn(div1, 1);
            root.Children.Add(div1);

            // --- Column 2: Notes List in Selected Folder ---
            var listCol = new DockPanel
            {
                Background = _theme.Canvas,
                LastChildFill = true
            };

            var listTop = new StackPanel { Margin = new Thickness(10, 12, 10, 8) };

            var newNoteBtn = UiFactory.CreatePillButton(
                "+ New Text Note",
                _theme.AccentSlateSoft,
                _theme.AccentSlate,
                _theme.Hover,
                new Thickness(10, 7, 10, 7),
                12.5,
                7);
            newNoteBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            newNoteBtn.Click += (s, e) => StartNewNote();
            listTop.Children.Add(newNoteBtn);

            _searchBox = UiFactory.CreateStyledTextBox(_theme, "Search notes...", 12);
            _searchBox.Height = 30;
            _searchBox.Margin = new Thickness(0, 8, 0, 0);
            _searchBox.Text = _searchQuery;
            _searchBox.TextChanged += (s, e) =>
            {
                _searchQuery = _searchBox.Text ?? string.Empty;
                RefreshNotesList();
            };
            listTop.Children.Add(_searchBox);

            DockPanel.SetDock(listTop, Dock.Top);
            listCol.Children.Add(listTop);

            _notesListPanel = new StackPanel { Margin = new Thickness(6, 2, 6, 10) };
            var notesScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _notesListPanel
            };
            listCol.Children.Add(notesScroll);

            Grid.SetColumn(listCol, 2);
            root.Children.Add(listCol);

            // Divider 2
            var div2 = new Border { Background = _theme.Border };
            Grid.SetColumn(div2, 3);
            root.Children.Add(div2);

            // --- Column 4: Notion-like Distraction-Free Text Editor ---
            var editorDock = new DockPanel
            {
                Background = _theme.Canvas,
                LastChildFill = true
            };

            // Top bar of editor
            var editorTop = new Border
            {
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(18, 10, 14, 10)
            };
            var editorTopDock = new DockPanel();

            var btnGroup = new StackPanel { Orientation = Orientation.Horizontal };

            _saveAsBtn = UiFactory.CreatePillButton(
                "Save As...",
                _theme.Sidebar,
                _theme.TextPrimary,
                _theme.Hover,
                new Thickness(10, 5, 10, 5),
                12,
                6,
                _theme.Border);
            _saveAsBtn.Margin = new Thickness(0, 0, 6, 0);
            _saveAsBtn.Click += (s, e) => SaveNoteWithDialog(forceDialog: true);

            _saveBtn = UiFactory.CreatePillButton(
                "Save",
                _theme.AccentSage,
                Brushes.White,
                _theme.AccentSage,
                new Thickness(14, 5, 14, 5),
                12,
                6);
            _saveBtn.Click += (s, e) => SaveNoteWithDialog(forceDialog: string.IsNullOrEmpty(_currentNoteFilePath));

            btnGroup.Children.Add(_saveAsBtn);
            btnGroup.Children.Add(_saveBtn);
            DockPanel.SetDock(btnGroup, Dock.Right);
            editorTopDock.Children.Add(btnGroup);

            _editorHeaderTitle = new TextBlock
            {
                Text = "Untitled Note",
                FontFamily = UiFactory.AppFont,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            editorTopDock.Children.Add(_editorHeaderTitle);

            editorTop.Child = editorTopDock;
            DockPanel.SetDock(editorTop, Dock.Top);
            editorDock.Children.Add(editorTop);

            // Bottom status bar
            var editorFooter = new Border
            {
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(18, 6, 18, 6)
            };
            _editorStatusText = new TextBlock
            {
                Text = "0 words  •  Ctrl+S to save",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                Foreground = _theme.TextMuted
            };
            editorFooter.Child = _editorStatusText;
            DockPanel.SetDock(editorFooter, Dock.Bottom);
            editorDock.Children.Add(editorFooter);

            // Main clean text writing canvas
            _editorBox = new TextBox
            {
                AcceptsReturn = true,
                AcceptsTab = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = _theme.TextPrimary,
                CaretBrush = _theme.TextPrimary,
                FontFamily = UiFactory.AppFont,
                FontSize = 14,
                Padding = new Thickness(20, 16, 20, 20)
            };
            _editorBox.TextChanged += (s, e) => UpdateWordCount();
            _editorBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    e.Handled = true;
                    SaveNoteWithDialog(forceDialog: string.IsNullOrEmpty(_currentNoteFilePath));
                }
            };
            editorDock.Children.Add(_editorBox);

            Grid.SetColumn(editorDock, 4);
            root.Children.Add(editorDock);

            Content = root;
        }

        private void RefreshFoldersAndNotes()
        {
            var folders = _storage.GetFolders(false);
            if (!folders.Any(f => string.Equals(f.Name, _selectedFolder, StringComparison.OrdinalIgnoreCase)))
            {
                _selectedFolder = folders.Count > 0 ? folders[0].Name : "General";
            }

            _foldersPanel.Children.Clear();
            foreach (var folder in folders)
            {
                bool isSelected = string.Equals(folder.Name, _selectedFolder, StringComparison.OrdinalIgnoreCase);
                _foldersPanel.Children.Add(CreateFolderRow(folder, isSelected));
            }

            RefreshNotesList();
        }

        private Border CreateFolderRow(NoteFolder folder, bool isSelected)
        {
            var row = new Border
            {
                Background = isSelected ? _theme.Selected : Brushes.Transparent,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 6, 6),
                Margin = new Thickness(0, 1, 0, 1),
                Cursor = Cursors.Hand
            };

            var dock = new DockPanel();

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Visibility = Visibility.Collapsed
            };
            var renameBtn = UiFactory.CreateIconButton(UiFactory.IconEdit, 12, _theme.TextSecondary, _theme.Hover, "Rename folder", 22);
            renameBtn.Click += (s, e) => { e.Handled = true; OnRenameFolder(folder.Name); };

            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 12, _theme.AccentTerra, _theme.AccentTerraSoft, "Delete folder", 22);
            delBtn.Click += (s, e) => { e.Handled = true; OnDeleteFolder(folder.Name); };

            actions.Children.Add(renameBtn);
            actions.Children.Add(delBtn);
            DockPanel.SetDock(actions, Dock.Right);
            dock.Children.Add(actions);

            var countText = new TextBlock
            {
                Text = folder.ItemCount.ToString(),
                FontFamily = UiFactory.AppFont,
                FontSize = 11,
                Foreground = _theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            DockPanel.SetDock(countText, Dock.Right);
            dock.Children.Add(countText);

            var icon = UiFactory.CreateIcon(UiFactory.IconFolder, 14, isSelected ? _theme.AccentSlate : _theme.TextSecondary, 1.7);
            icon.Margin = new Thickness(0, 0, 7, 0);
            DockPanel.SetDock(icon, Dock.Left);
            dock.Children.Add(icon);

            dock.Children.Add(new TextBlock
            {
                Text = folder.Name,
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = _theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            row.Child = dock;

            row.MouseEnter += (s, e) =>
            {
                if (!isSelected) row.Background = _theme.Hover;
                actions.Visibility = Visibility.Visible;
                countText.Visibility = Visibility.Collapsed;
            };
            row.MouseLeave += (s, e) =>
            {
                if (!isSelected) row.Background = Brushes.Transparent;
                actions.Visibility = Visibility.Collapsed;
                countText.Visibility = Visibility.Visible;
            };
            row.MouseLeftButtonUp += (s, e) =>
            {
                _selectedFolder = folder.Name;
                RefreshFoldersAndNotes();
            };

            return row;
        }

        private void RefreshNotesList()
        {
            _notesListPanel.Children.Clear();
            var notes = _storage.GetTextNotes(_selectedFolder);

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                string q = _searchQuery.Trim();
                notes = notes.Where(n =>
                    n.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (n.Preview != null && n.Preview.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            }

            if (notes.Count == 0)
            {
                _notesListPanel.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(_searchQuery)
                        ? "No notes in \"" + _selectedFolder + "\" yet.\nClick '+ New Text Note' to start."
                        : "No matching notes.",
                    FontFamily = UiFactory.AppFont,
                    FontSize = 12,
                    Foreground = _theme.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(8, 16, 8, 8)
                });
                return;
            }

            foreach (var note in notes)
            {
                bool isCurrent = string.Equals(note.FilePath, _currentNoteFilePath, StringComparison.OrdinalIgnoreCase);
                _notesListPanel.Children.Add(CreateNoteRow(note, isCurrent));
            }
        }

        private Border CreateNoteRow(TextNoteItem note, bool isCurrent)
        {
            var card = new Border
            {
                Background = isCurrent ? _theme.Selected : Brushes.Transparent,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 8, 8, 8),
                Margin = new Thickness(0, 1, 0, 2),
                Cursor = Cursors.Hand
            };

            var stack = new StackPanel();

            var topDock = new DockPanel();
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
            var renBtn = UiFactory.CreateIconButton(UiFactory.IconEdit, 11.5, _theme.TextSecondary, _theme.Hover, "Rename note", 20);
            renBtn.Click += (s, e) => { e.Handled = true; OnRenameNote(note); };
            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 11.5, _theme.AccentTerra, _theme.AccentTerraSoft, "Delete note", 20);
            delBtn.Click += (s, e) => { e.Handled = true; OnDeleteNote(note); };
            actions.Children.Add(renBtn);
            actions.Children.Add(delBtn);
            DockPanel.SetDock(actions, Dock.Right);
            topDock.Children.Add(actions);

            topDock.Children.Add(new TextBlock
            {
                Text = note.Title,
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(topDock);

            if (!string.IsNullOrWhiteSpace(note.Preview))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = note.Preview,
                    FontFamily = UiFactory.AppFont,
                    FontSize = 11.5,
                    Foreground = _theme.TextSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 2, 0, 2)
                });
            }

            stack.Children.Add(new TextBlock
            {
                Text = note.ModifiedAt.ToString("MMM dd, hh:mm tt"),
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                Foreground = _theme.TextMuted
            });

            card.Child = stack;

            card.MouseEnter += (s, e) =>
            {
                if (!isCurrent) card.Background = _theme.Hover;
                actions.Visibility = Visibility.Visible;
            };
            card.MouseLeave += (s, e) =>
            {
                if (!isCurrent) card.Background = Brushes.Transparent;
                actions.Visibility = Visibility.Collapsed;
            };
            card.MouseLeftButtonUp += (s, e) => OpenNote(note);

            return card;
        }

        private void StartNewNote()
        {
            _currentNoteFilePath = null;
            _currentNoteTitle = null;
            _editorBox.Text = string.Empty;
            UpdateEditorHeader();
            RefreshNotesList();
            _editorBox.Focus();
        }

        private void OpenNote(TextNoteItem note)
        {
            _currentNoteFilePath = note.FilePath;
            _currentNoteTitle = note.Title;
            _editorBox.Text = _storage.ReadTextNote(note.FilePath);
            UpdateEditorHeader();
            RefreshNotesList();
        }

        private void SaveNoteWithDialog(bool forceDialog)
        {
            string content = _editorBox.Text ?? string.Empty;

            if (!forceDialog && !string.IsNullOrEmpty(_currentNoteFilePath))
            {
                _currentNoteFilePath = _storage.SaveTextNote(_selectedFolder, _currentNoteTitle, content, _currentNoteFilePath);
                UpdateEditorHeader("Saved");
                RefreshFoldersAndNotes();
                return;
            }

            // Show Save Naming Dialog with default date pre-filled AND pre-selected so typing erases it!
            var folders = _storage.GetFolders(false).Select(f => f.Name).ToList();
            string defaultName = string.IsNullOrEmpty(_currentNoteTitle)
                ? StorageService.DefaultDateTitle()
                : _currentNoteTitle;

            var dlg = new SaveNameDialog(
                _theme,
                "Save Text Note",
                "Start typing to replace the default date name, or press Enter to keep it.",
                defaultName,
                "Save Note",
                folders,
                _selectedFolder);
            dlg.Owner = _getOwnerWindow();

            if (dlg.ShowDialog() == true)
            {
                string chosenFolder = string.IsNullOrEmpty(dlg.SelectedFolder) ? _selectedFolder : dlg.SelectedFolder;
                string chosenName = string.IsNullOrWhiteSpace(dlg.EnteredName)
                    ? StorageService.DefaultDateTitle()
                    : dlg.EnteredName;

                _selectedFolder = chosenFolder;
                _currentNoteFilePath = _storage.SaveTextNote(chosenFolder, chosenName, content, forceDialog ? null : _currentNoteFilePath);
                _currentNoteTitle = System.IO.Path.GetFileNameWithoutExtension(_currentNoteFilePath);
                UpdateEditorHeader("Saved");
                RefreshFoldersAndNotes();
            }
        }

        private void OnCreateFolder()
        {
            var dlg = new SaveNameDialog(
                _theme,
                "New Text Folder",
                "Create a subfolder to organize your text notes.",
                "New Folder",
                "Create");
            dlg.Owner = _getOwnerWindow();

            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                try
                {
                    var created = _storage.CreateFolder(false, dlg.EnteredName);
                    _selectedFolder = created.Name;
                    RefreshFoldersAndNotes();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void OnRenameFolder(string oldName)
        {
            var dlg = new SaveNameDialog(
                _theme,
                "Rename Folder",
                "Enter a new name for \"" + oldName + "\".",
                oldName,
                "Rename");
            dlg.Owner = _getOwnerWindow();

            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                try
                {
                    var renamed = _storage.RenameFolder(false, oldName, dlg.EnteredName);
                    if (string.Equals(_selectedFolder, oldName, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedFolder = renamed.Name;
                        if (!string.IsNullOrEmpty(_currentNoteFilePath))
                        {
                            string fileName = System.IO.Path.GetFileName(_currentNoteFilePath);
                            _currentNoteFilePath = System.IO.Path.Combine(renamed.FullPath, fileName);
                        }
                    }
                    RefreshFoldersAndNotes();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void OnDeleteFolder(string folderName)
        {
            var res = MessageBox.Show(
                "Delete folder \"" + folderName + "\" and all text notes inside it?",
                "Delete Folder",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (res == MessageBoxResult.Yes)
            {
                _storage.DeleteFolder(false, folderName);
                if (string.Equals(_selectedFolder, folderName, StringComparison.OrdinalIgnoreCase))
                {
                    _currentNoteFilePath = null;
                    _currentNoteTitle = null;
                    _editorBox.Text = string.Empty;
                }
                RefreshFoldersAndNotes();
                UpdateEditorHeader();
            }
        }

        private void OnRenameNote(TextNoteItem note)
        {
            var dlg = new SaveNameDialog(
                _theme,
                "Rename Text Note",
                "Enter a new title for this note.",
                note.Title,
                "Rename");
            dlg.Owner = _getOwnerWindow();

            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                string newPath = _storage.RenameFile(note.FilePath, dlg.EnteredName);
                if (string.Equals(_currentNoteFilePath, note.FilePath, StringComparison.OrdinalIgnoreCase))
                {
                    _currentNoteFilePath = newPath;
                    _currentNoteTitle = System.IO.Path.GetFileNameWithoutExtension(newPath);
                    UpdateEditorHeader();
                }
                RefreshFoldersAndNotes();
            }
        }

        private void OnDeleteNote(TextNoteItem note)
        {
            var res = MessageBox.Show(
                "Delete note \"" + note.Title + "\"?",
                "Delete Note",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                _storage.DeleteFile(note.FilePath);
                if (string.Equals(_currentNoteFilePath, note.FilePath, StringComparison.OrdinalIgnoreCase))
                {
                    StartNewNote();
                }
                RefreshFoldersAndNotes();
            }
        }

        private void UpdateEditorHeader(string flashStatus = null)
        {
            if (_editorHeaderTitle == null) return;
            _editorHeaderTitle.Text = string.IsNullOrEmpty(_currentNoteTitle)
                ? "Untitled Note  (" + _selectedFolder + ")"
                : _currentNoteTitle;
            UpdateWordCount(flashStatus);
        }

        private void UpdateWordCount(string flashStatus = null)
        {
            if (_editorStatusText == null || _editorBox == null) return;
            string text = _editorBox.Text ?? string.Empty;
            int words = string.IsNullOrWhiteSpace(text)
                ? 0
                : text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;

            string suffix = string.IsNullOrEmpty(flashStatus) ? "Ctrl+S to save" : flashStatus + " at " + DateTime.Now.ToString("hh:mm tt");
            _editorStatusText.Text = string.Format("{0} {1}  •  {2} chars  •  {3}",
                words, words == 1 ? "word" : "words", text.Length, suffix);
        }
    }
}
