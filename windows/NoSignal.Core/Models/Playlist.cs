using System;
using System.Collections.Generic;

namespace NoSignal.Core.Models
{
    public class Playlist
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverImagePath { get; set; } = string.Empty;
        public List<string> TrackIds { get; set; } = new List<string>();
    }
}
