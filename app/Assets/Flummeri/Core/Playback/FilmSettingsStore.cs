using System;
using Flummeri.Core.Storage;
using Newtonsoft.Json;

namespace Flummeri.Core.Playback
{
    /// <summary>
    /// How each film was last watched (screen and picture, not speed), kept on the
    /// device per server, user and item, so a film tuned once stays tuned. The
    /// picture dials are kept relative to the user's taste. A saved entry that
    /// can't be read counts as none.
    /// </summary>
    public sealed class FilmSettingsStore
    {
        private const string FilmPrefix = "flummeri.film.";

        private readonly IKeyValueStore _store;

        public FilmSettingsStore(IKeyValueStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>The film's saved view, at normal speed, or null if it hasn't been saved (or can't be read).</summary>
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
                if (dto == null
                    || !Enum.IsDefined(typeof(ScreenShape), dto.Shape)
                    || !Enum.IsDefined(typeof(AspectChoice), dto.Aspect))
                {
                    return null;
                }

                var picture = (PictureAdjustments.DefaultFor(hdr, taste) with
                {
                    Brightness = dto.Brightness,
                    Contrast = dto.Contrast,
                    Warmth = dto.Warmth,
                }).Clamped();
                return (ViewSettings.Default with { Shape = dto.Shape, Aspect = dto.Aspect, Picture = picture }).WithSize(dto.Size);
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
                Size = view.Size,
                Shape = view.Shape,
                Aspect = view.Aspect,
                Brightness = view.Picture.Brightness,
                Contrast = view.Picture.Contrast,
                Warmth = view.Picture.Warmth,
            };
            _store.Set(KeyOf(film), JsonConvert.SerializeObject(dto));
        }

        private static string KeyOf(FilmKey film) => $"{FilmPrefix}{film.ServerId}.{film.UserId}.{film.ItemId}";

        private sealed class FilmDto
        {
            public float Size { get; set; } = 1f;

            public ScreenShape Shape { get; set; }

            public AspectChoice Aspect { get; set; }

            public float Brightness { get; set; }

            public float Contrast { get; set; }

            public float Warmth { get; set; }
        }
    }
}
