using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Wpf.Helpers
{
    public static class Converters
    {
        private static BooleanVisibilityConverter _boolVisConverter;

        public static BooleanVisibilityConverter BooleanVisibilityConverter => _boolVisConverter ?? (_boolVisConverter = new BooleanVisibilityConverter());
    }
}
