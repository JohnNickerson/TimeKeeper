using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace UnitTests
{
    public class ViewModelTests
    {
        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            mockmapper.Save(new AssimilationSoftware.PimData.Model.TimeLogEntry { Billable = false, Client = "testclient", EndTime = nowish, ID = Guid.NewGuid(), Note = "testnote", StartTime = nowish.AddHours(-1), Ticket = "testticket" });

            var cli = new AssimilationSoftware.TimeKeeper.CLI.ViewModel(mockmapper);
            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper);

            Assert.Equal(cli.GetRemainingTime(), core.WeeklySummary.RemainingTime);
        }
    }
}
