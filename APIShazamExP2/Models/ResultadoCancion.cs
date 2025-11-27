using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace APIShazamExP2.Models
{
    public class ResultadoCancion
    {
        public string Titulo { get; set; }
        public string Artista { get; set; }
        public string EnlaceSpotifyEmbed { get; set; } // URL para el iframe de Spotify
    }
}