using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.Serialization;

namespace WallpaperJournal.Models
{
    [DataContract]
    public sealed class Visit
    {
        [DataMember] public string Date { get; set; }
        [DataMember] public string Place { get; set; }
        [DataMember] public string Company { get; set; }
        [DataMember] public string Story { get; set; }
        [DataMember] public string[] Photos { get; set; }
    }

    [DataContract]
    public sealed class WallpaperRecord : INotifyPropertyChanged
    {
        private bool isSelected;

        public event PropertyChangedEventHandler PropertyChanged;

        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public DateTime CapturedAt { get; set; }

        [DataMember]
        public string ImagePath { get; set; }

        [DataMember]
        public string OriginalPath { get; set; }

        [DataMember]
        public string FileName { get; set; }

        [DataMember]
        public string Sha256 { get; set; }

        [DataMember]
        public int Width { get; set; }

        [DataMember]
        public int Height { get; set; }

        [DataMember]
        public long FileSize { get; set; }

        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string Location { get; set; }

        [DataMember]
        public string Story { get; set; }

        [DataMember]
        public string Copyright { get; set; }

        [DataMember]
        public string SourceUrl { get; set; }

        [DataMember]
        public string Note { get; set; }

        [DataMember]
        public bool IsFavorite { get; set; }

        [DataMember(EmitDefaultValue=false)] public bool Wanted { get; set; }
        [DataMember(EmitDefaultValue=false)] public Visit Trip { get; set; }
        public bool HasVisit { get { return Trip != null; } }
        public string TravelState { get { return Trip != null ? L.T("已打卡") : Wanted ? L.T("想去") : L.T("已记录"); } }
        public string[] VisitPhotos { get { return Trip == null || Trip.Photos == null ? new string[0] : Trip.Photos; } }

        [DataMember(EmitDefaultValue=false)] public string SourceName { get; set; }
        [DataMember(EmitDefaultValue=false)] public string CountryOverride { get; set; }
        [DataMember(EmitDefaultValue=false)] public string CityOverride { get; set; }
        [DataMember(EmitDefaultValue=false)] public string SiteOverride { get; set; }
        [DataMember(EmitDefaultValue=false)] public double? PinX { get; set; }
        [DataMember(EmitDefaultValue=false)] public double? PinY { get; set; }
        [DataMember(EmitDefaultValue=false)] public bool Edited { get; set; }

        // Original fields remain the source for location detection and legacy readers.
        [DataMember(EmitDefaultValue=false)] public Services.BingStories Bilingual { get; set; }
        [DataMember(EmitDefaultValue=false)] public string BingPhotoId { get; set; }
        [DataMember(EmitDefaultValue=false)] public bool CustomTitle { get; set; }
        [DataMember(EmitDefaultValue=false)] public bool CustomStory { get; set; }
        [IgnoreDataMember] public bool HasBilingual {
            get { return Bilingual != null && Bilingual.Complete(Services.BingStories.IdFrom(SourceUrl))
                && (string.IsNullOrEmpty(BingPhotoId) || BingPhotoId == Bilingual.PhotoId); }
        }
        [IgnoreDataMember] public string DisplayStory {
            get { return HasBilingual && !CustomStory
                ? (L.IsEnglish ? Bilingual.EnglishStory : Bilingual.ChineseStory) : Story; }
        }

        internal void NotifyStory()
        {
            var handler = PropertyChanged;
            if (handler == null) return;
            handler(this, new PropertyChangedEventArgs("DisplayTitle"));
            handler(this, new PropertyChangedEventArgs("DisplayStory"));
        }

        private bool current;
        [IgnoreDataMember]
        public bool IsCurrent
        {
            get { return current; }
            set { SetFlag(ref current, value, "IsCurrent"); }
        }

        private void SetFlag(ref bool field, bool value, string property)
        {
            if (field == value) return;
            field = value;
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(property));
        }

        [IgnoreDataMember]
        public bool IsSelected
        {
            get { return isSelected; }
            set
            {
                if (isSelected == value)
                {
                    return;
                }

                isSelected = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null)
                {
                    handler(this, new PropertyChangedEventArgs("IsSelected"));
                }
            }
        }

        [IgnoreDataMember]
        public string DisplayTitle
        {
            get
            {
                if (HasBilingual && !CustomTitle) return L.IsEnglish ? Bilingual.EnglishTitle : Bilingual.ChineseTitle;
                return string.IsNullOrWhiteSpace(Title) ? L.T("未命名壁纸") : Title;
            }
        }

        [IgnoreDataMember]
        public string DisplayDate
        {
            get
            {
                return CapturedAt.ToString("yyyy.MM.dd  HH:mm");
            }
        }

        [IgnoreDataMember]
        public string ResolutionText
        {
            get
            {
                return Width > 0 && Height > 0
                    ? string.Format("{0} × {1}", Width, Height)
                    : L.T("分辨率未知");
            }
        }

        [IgnoreDataMember]
        public string FileSizeText
        {
            get
            {
                if (FileSize < 1024)
                {
                    return string.Format("{0} B", FileSize);
                }

                if (FileSize < 1024 * 1024)
                {
                    return string.Format("{0:0.0} KB", FileSize / 1024.0);
                }

                return string.Format("{0:0.0} MB", FileSize / (1024.0 * 1024.0));
            }
        }

        [IgnoreDataMember]
        public string ShortHash
        {
            get
            {
                return string.IsNullOrWhiteSpace(Sha256) || Sha256.Length < 12
                    ? L.T("未知")
                    : Sha256.Substring(0, 12).ToUpperInvariant();
            }
        }

        [IgnoreDataMember]
        public string LocalFileName
        {
            get
            {
                return string.IsNullOrWhiteSpace(ImagePath)
                    ? string.Empty
                    : Path.GetFileName(ImagePath);
            }
        }
    }
}
