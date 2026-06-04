using System.Text;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using System.IO.Abstractions.TestingHelpers;
using AssimilationSoftware.TimeKeeper.Core.Extensions;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ClockifyTxtImportTests
    {
        [Fact]
        public void Test_Clockify_Txt_Import_Constructor()
        {
            // Arrange
            var fileName = "test.Txt";

            // Act
            var clockifyImport = new ClockifyTxtImporter(fileName);

            // Assert
            Assert.NotNull(clockifyImport);
            Assert.Equal(fileName, clockifyImport.FileName);
        }

        [Fact]
        public void Test_Clockify_Txt_Import_FileSystem_Constructor()
        {
            // Arrange
            var fileName = "clockify.Txt";
            var fileSystem = new MockFileSystem();

            // Act
            var clockifyImport = new ClockifyTxtImporter(fileName, fileSystem);

            // Assert
            Assert.NotNull(clockifyImport);
        }

        [Fact]
        public void Test_Clockify_Txt_Import_Validate()
        {
            // Arrange
            var TxtLine = @"Detailed report
18/05/2026 - 24/05/2026
Total: 07:15:21 Billable: 00:00:00 Amount: 0,00 AUD
Date Description Duration User
18/05/2026 Dev analysis
QPS - ITAS - [wfh]
02:28:51
12:32:22 - 15:01:13
John
Work time Created with Clockify 1";
            var clockifyImport = new ClockifyTxtImporter("fakeFile.Txt");

            // Act
            var result = clockifyImport.Validate(TxtLine);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void Test_Clockify_Txt_Import_LoadAll()
        {
            // Arrange
            var fileName = @"D:\Temp\TimekeeperTest\test.Txt";
            var fileSystem = new MockFileSystem();
            var clockifyImport = new ClockifyTxtImporter(fileName, fileSystem);

            // Create a mock Txt file with test data
            var TxtContent = new StringBuilder();
            var TxtLine = @"Detailed report
18/05/2026 - 24/05/2026
Total: 07:15:21 Billable: 00:00:00 Amount: 0,00 AUD
Date Description Duration User
18/05/2026 Dev analysis
QPS - ITAS - [wfh]
02:28:51
12:32:22 - 15:01:13
John
18/05/2026 (Without Description)
QPS - Meetings - Story refinement - [wfh]
00:54:19
10:03:13 - 10:57:32
John
Work time Created with Clockify 1";
            TxtContent.AppendLine(TxtLine);
            fileSystem.AddDirectory(fileSystem.Path.GetDirectoryName(fileName));

            fileSystem.AddFile(fileName, new MockFileData(TxtContent.ToString()));

            // Act
            var entries = clockifyImport.LoadAll();

            // Assert
            Assert.NotNull(entries);
            Assert.Equal(2, entries.Count());
            Assert.Equal("Dev analysis", entries.ElementAt(0).Note);
            Assert.Equal("Story refinement", entries.ElementAt(1).Note);
            Assert.Equal(DateTime.Parse("18/05/2026 12:32:22"), entries.ElementAt(0).StartTime);
            Assert.Equal(DateTime.Parse("18/05/2026 10:03:13"), entries.ElementAt(1).StartTime);
            Assert.Equal(DateTime.Parse("18/05/2026 15:01:13"), entries.ElementAt(0).EndTime);
            Assert.Equal(DateTime.Parse("18/05/2026 10:57:32"), entries.ElementAt(1).EndTime);
            Assert.Equal("QPS", entries.ElementAt(0).Client);
            Assert.Equal("QPS", entries.ElementAt(1).Client);
            Assert.Equal("ITAS", entries.ElementAt(0).Project);
            Assert.Equal("Meetings", entries.ElementAt(1).Project);
        }

        [Fact]
        public void Test_Clockify_Txt_Import_Dashed_Tags()
        {
            // Arrange
            var fileName = @"D:\Temp\TimekeeperTest\test.Txt";
            var fileSystem = new MockFileSystem();
            var clockifyImport = new ClockifyTxtImporter(fileName, fileSystem);

            // Create a mock Txt file with test data
            var TxtContent = new StringBuilder();
            var TxtLine = @"Detailed report
18/05/2026 - 24/05/2026
Total: 37:25:33 Billable: 00:00:00 Amount: 0,00 AUD
Date Description Duration User
27/05/2026 (Without Description)
QPS - Meetings - Daily stand-up - [in-office]
00:21:12
09:00:22 - 09:21:34
John
Work time Created with Clockify 1";
            TxtContent.AppendLine(TxtLine);
            fileSystem.AddDirectory(fileSystem.Path.GetDirectoryName(fileName));

            fileSystem.AddFile(fileName, new MockFileData(TxtContent.ToString()));

            // Act
            var entries = clockifyImport.LoadAll();

            // Assert
            Assert.NotNull(entries);
            Assert.Single(entries);
            Assert.Equal("Daily stand-up", entries.ElementAt(0).Note);
            Assert.Equal(DateTime.Parse("27/05/2026 09:00:22"), entries.ElementAt(0).StartTime);
            Assert.Equal(DateTime.Parse("27/05/2026 09:21:34"), entries.ElementAt(0).EndTime);
            Assert.Equal("QPS", entries.ElementAt(0).Client);
            Assert.Equal("Meetings", entries.ElementAt(0).Project);
        }
    }
}