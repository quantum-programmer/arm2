using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Media;

namespace ARM.Helpers
{
    public static class ProdColorMapper
    {
        public static IBrush FromIndex(int? index)
        {
            return index switch
            {
                1 => new SolidColorBrush(Color.FromRgb(255, 250, 205)),
                2 => new SolidColorBrush(Color.FromRgb(212, 193, 180)),
                3 => new SolidColorBrush(Color.FromRgb(178, 161, 178)),
                4 => new SolidColorBrush(Color.FromRgb(208, 239, 255)),
                5 => new SolidColorBrush(Color.FromRgb(175, 213, 210)),
                6 => new SolidColorBrush(Color.FromRgb(255, 166, 166)), 
                7 => new SolidColorBrush(Color.FromRgb(178, 255, 197)), 
                8 => new SolidColorBrush(Color.FromRgb(207, 207, 207)), 
                9 => new SolidColorBrush(Color.FromRgb(255, 212, 174)), 
                10 => new SolidColorBrush(Color.FromRgb(207, 255, 218)),
                11 => new SolidColorBrush(Color.FromRgb(255, 204, 211)),
                12 => new SolidColorBrush(Color.FromRgb(153, 191, 177)),
                13 => new SolidColorBrush(Color.FromRgb(208, 239, 255)),
                _ => Brushes.Black
            };
        }
    }
}

