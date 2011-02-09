using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AssimilationSoftware.TimeKeeper
{
    public class Ticket
    {
        #region Fields
        public string Code;
        public string Client;
        public bool Chargeable;
        
        /// <summary>
        /// Records whether extra time (over 8 hours) has been approved.
        /// </summary>
        public bool Approved;
        #endregion
    }
}
