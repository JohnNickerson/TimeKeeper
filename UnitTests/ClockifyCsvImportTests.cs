using System.Text;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using System.IO.Abstractions.TestingHelpers;
using AssimilationSoftware.TimeKeeper.Core.Extensions;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ClockifyImportTests
    {
        [Fact]
        public void Test_Clockify_Csv_Import_Constructor()
        {
            // Arrange
            var fileName = "test.csv";

            // Act
            var clockifyImport = new ClockifyCsvImporter(fileName);

            // Assert
            Assert.NotNull(clockifyImport);
            Assert.Equal(fileName, clockifyImport.FileName);
        }

        [Fact]
        public void Test_Clockify_Csv_Import_FileSystem_Constructor()
        {
            // Arrange
            var fileName = "clockify.csv";
            var fileSystem = new MockFileSystem();

            // Act
            var clockifyImport = new ClockifyCsvImporter(fileName, fileSystem);

            // Assert
            Assert.NotNull(clockifyImport);
        }

        [Fact]
        public void Test_Clockify_Csv_Import_Validate()
        {
            // Arrange
            var csvLine = "\"Admin\",\"\",\"\",\"\",\"John\",\"\",\"mokalusofborg@gmail.com\",\"wfh\",\"No\",\"02/05/2025\",\"11:38:00\",\"02/05/2025\",\"12:00:11\",\"00:22:11\",\"0.37\",\"0.00\",\"0.00\"";
            var clockifyImport = new ClockifyCsvImporter("fakeFile.csv");

            // Act
            var tokens = csvLine.Tokenise();
            Console.WriteLine(tokens);
            var result = clockifyImport.Validate(tokens);

            // Assert
            Assert.Equal("02/05/2025", tokens[9]);
            Assert.True(result);
        }

        [Fact]
        public void Test_Clockify_Csv_Import_LoadAll()
        {
            // Arrange
            var fileName = @"D:\Temp\TimekeeperTest\test.csv";
            var fileSystem = new MockFileSystem();
            var clockifyImport = new ClockifyCsvImporter(fileName, fileSystem);

            // Create a mock CSV file with test data
            var csvContent = new StringBuilder();
            csvContent.AppendLine("\"Project\",\"Client\",\"Description\",\"Task\",\"User\",\"Group\",\"Email\",\"Tags\",\"Billable\",\"Start Date\",\"Start Time\",\"End Date\",\"End Time\",\"Duration (h)\",\"Duration (decimal)\",\"Billable Rate (USD)\",\"Billable Amount (USD)\"");
            csvContent.AppendLine("\"Admin\",\"\",\"\",\"\",\"John\",\"\",\"mokalusofborg@gmail.com\",\"wfh\",\"No\",\"02/05/2025\",\"11:38:00\",\"02/05/2025\",\"12:00:11\",\"00:22:11\",\"0.37\",\"0.00\",\"0.00\"");
            csvContent.AppendLine("\"Meetings\",\"\",\"World password day briefing\",\"\",\"John\",\"\",\"mokalusofborg@gmail.com\",\"wfh\",\"No\",\"02/05/2025\",\"10:35:37\",\"02/05/2025\",\"11:37:55\",\"01:02:18\",\"1.04\",\"0.00\",\"0.00\"");

            fileSystem.AddDirectory(fileSystem.Path.GetDirectoryName(fileName));

            fileSystem.AddFile(fileName, new MockFileData(csvContent.ToString()));

            // Act
            var entries = clockifyImport.LoadAll();

            // Assert
            Assert.NotNull(entries);
            Assert.Equal(2, entries.Count());
        }
    }
}