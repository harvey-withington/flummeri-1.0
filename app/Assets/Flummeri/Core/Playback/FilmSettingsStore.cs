using System;
using Flummeri.Core.Storage;
using Newtonsoft.Json;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// What belongs to each film, kept on the device per server, user and item: its
    /// aspect, its tuning and the user's touch on the picture dials, so a film
    /// tuned once stays tuned. The screen and the picture taste are the user's,
    /// for every film (<see cref="ScreenSettings"/>, <see cref="PictureTaste"/>).
    /// A saved entry that can't be read counts as none.
    /// </summary>
    public sealed class FilmSettingsStore
    {
        private const string FilmPrefix = "flummeri.film.";

        private readonly IKeyValueStore _store;

        public FilmSettingsStore(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>
        /// The film's saved view (aspect and picture; the default screen and normal
        /// speed), or null if it hasn't been saved (or can't be read).
        /// </summary>
        public ViewSettings? Load(FilmKey film, bool hdr, PictureTaste taste)
        {
            var json = _store.Get(KeyOf(film));
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                var dto = JsonConvert.DeserializeObject<FilmDto>(json!);
                if (dto == null || !Enum.IsDefined(typeof(AspectChoice), dto.Aspect))
                {
                    return null;
                }

                var picture = (PictureAdjustments.DefaultFor(hdr, taste) with
                {
                    Brightness = dto.Brightness,
                    Contrast = dto.Contrast,
                    Warmth = dto.Warmth,
                    Tuning = new PictureTuning(dto.TuneBrightness, dto.TuneContrast).Clamped(),
                }).Clamped();
                return ViewSettings.Default with { Aspect = dto.Aspect, Picture = picture };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public void Save(FilmKey film, ViewSettings view)
        {
            var dto = new FilmDto
            {
                Aspect = view.Aspect,
                Brightness = view.Picture.Brightness,
                Contrast = view.Picture.Contrast,
                Warmth = view.Picture.Warmth,
                TuneBrightness = view.Picture.Tuning.Brightness,
                TuneContrast = view.Picture.Tuning.Contrast,
            };
            _store.Set(KeyOf(film), JsonConvert.SerializeObject(dto));
        }

        private static string KeyOf(FilmKey film) => $"{FilmPrefix}{film.ServerId}.{film.UserId}.{film.ItemId}";

        private sealed class FilmDto
        {
            public AspectChoice Aspect { get; set; }

            public float Brightness { get; set; }

            public float Contrast { get; set; }

            public float Warmth { get; set; }

            public float TuneBrightness { get; set; }

            public float TuneContrast { get; set; }
        }
    }
}
