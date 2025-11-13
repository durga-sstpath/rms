
namespace SMAARTRailway.API.Controllers
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using SMAARTRailway.BAL;
    using SMAARTRailway.DAL.Services;
    using SMAARTRailway.Model;

    /// <summary>
    /// Controller handles API requests related to Loco Trips of Indian Railways.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class TripAnalysisController : ControllerBase
    {
        private readonly IConfiguration _config;
        ILogger<TripAnalysisController> _logger;
        private readonly string MasterFilesUploadPath;
        private readonly string SPMsFilesUploadPath;
        private readonly string ReportsUploadPath;

        private readonly SmartRailwayRepository _repository;
        private readonly List<string> MasterFileCategories = ["CAUTION_ORDER", "RUNNING_TIME", "SECTION"];

        /// <summary>
        /// 
        /// </summary>
        /// <param name="config"></param>
        public TripAnalysisController(IConfiguration config, ILogger<TripAnalysisController> logger)
        {
            _config = config;
            _logger = logger;
            MasterFilesUploadPath = _config.GetValue<string>("FileUpload:MastersPath") ?? "Masters";
            SPMsFilesUploadPath = _config.GetValue<string>("FileUpload:SPMsPath") ?? "SPM";
            ReportsUploadPath = _config.GetValue<string>("FileUpload:ReportsPath") ?? "Report";
            _repository = new SmartRailwayRepository(_config);
        }

        /// <summary>
        /// [ Get Trip Analyses ]
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetTripAnalyses")]
        public async Task<IActionResult> GetTripAnalyses()
        {
            try
            {
                return Ok(await _repository.GetTripAnalyses());
            }
            catch (Exception ex)
            {
                _logger?.LogError("Failed to get Trip Analyses. ERROR: " + ex.Message);
                return StatusCode(500, "Failed to get Trip Analyses. ERROR: " + ex.Message);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="requestId"></param>
        /// <param name="startTime"></param>
        /// <param name="endTime"></param>
        /// <returns></returns>
        [HttpPost("analyzeTrip")]
        public async Task<IActionResult> AnalyzeTrip(Guid requestId, string startTime = "00:00:00", string endTime = "23:59:59")
        {
            if (requestId == Guid.Empty)
                return BadRequest("Invalid Trip Analysis Request Id.");
            TimeOnly filterStartTime = TimeOnly.MinValue;
            TimeOnly filterEndTime = TimeOnly.MaxValue;
            if (startTime != null)
            {
                _ = TimeOnly.TryParse(startTime, out filterStartTime);
            }
            if (endTime != null)
            {
                _ = TimeOnly.TryParse(endTime, out filterEndTime);
            }
            if (requestId != Guid.Empty)
            {
                try
                {
                    var requestData = await _repository.GetTripAnalysisRequest(requestId);

                    if (requestData == null || requestData.TripHeader == null)
                        return BadRequest(new { ErrorMessage = $"Trip Analysis Request #'{requestId.ToString()}' not found." });

                    string spmFilePath = GetSPMdirectoryPath(requestId.ToString());
                    if (string.IsNullOrWhiteSpace(spmFilePath) || !System.IO.Directory.Exists(spmFilePath))
                        return BadRequest(new { ErrorMessage = $"SPM file for Trip Analysis Request #'{requestId.ToString()}' not found." });
                    else
                    {
                        var spmFiles = Directory.GetFiles(spmFilePath);
                        if (spmFiles == null || spmFiles.Length == 0)
                            return BadRequest(new { ErrorMessage = $"SPM file for Trip Analysis Request #'{requestId.ToString()}' not found." });
                        spmFilePath = spmFiles[0]; // Assuming only one SPM file per request
                    }

                    var masterFiles = new List<string>();
                    foreach (var category in MasterFileCategories)
                    {
                        var masterFilePath = GetMasterFilePath(requestId.ToString(), category);
                        if (Directory.Exists(masterFilePath))
                        {
                            var files = Directory.GetFiles(masterFilePath);
                            if (files != null && files.Length > 0)
                                masterFiles.Add(files[0]); // Assuming only one master file per category is uploaded.
                        }
                    }
                    if (masterFiles.Count > 0)
                    {
                        // Master files also available, Proceed with analysis
                    }

                    AnalyzeSPM engine = new(spmFilePath, masterFiles);
                    TripAnalysisResult analysisResult = engine.ProcessAndAnalyze(filterStartTime, filterEndTime);
                    if (analysisResult != null)
                    {
                        analysisResult.AnalysisRequestId = requestId.ToString();
                        analysisResult.Header = new TripLocoPilots
                        {
                            TripDate = requestData.TripHeader.TripDate,
                            CheckedBy = requestData.TripHeader.CheckedBy,
                            LPCrewId = requestData.LocoPilot.CrewId,
                            LPFirstName = requestData.LocoPilot.FirstName,
                            LPLastName = requestData.LocoPilot.LastName,
                            LPDesignation = requestData.LocoPilot.Designation,
                            LPHeadQuarters = requestData.LocoPilot.HeadQuarters,
                            LPCliName = requestData.LocoPilot.CliName,
                            ALPCrewId = requestData.AsstLocoPilot.CrewId,
                            ALPFirstName = requestData.AsstLocoPilot.FirstName,
                            ALPLastName = requestData.AsstLocoPilot.LastName,
                            ALPDesignation = requestData.AsstLocoPilot.Designation,
                            ALPHeadQuarters = requestData.AsstLocoPilot.HeadQuarters,
                            ALPCliName = requestData.AsstLocoPilot.CliName,
                            LocoNo = requestData.Loco.LocoNo,
                            LocoType = requestData.Loco.LocoType,
                            SPM = requestData.Loco.SPM,
                            HeadQuarters = requestData.Loco.HeadQuarters,
                            TrainNo = requestData.Train.TrainNo,
                            Departure = requestData.Train.Departure,
                            Arrival = requestData.Train.Arrival,
                            StationFrom = requestData.Section.StationFrom,
                            FromKMNo = requestData.Section.FromKMNo,
                            StationTo = requestData.Section.StationTo,
                            ToKMNo = requestData.Section.ToKMNo,
                            SectionName = requestData.Section.SectionName,
                            Direction = requestData.Section.Direction,
                            TrainMPS = requestData.Section.TrainMPS,
                        };
                    }
                    else
                    {
                        return StatusCode(500, new { ErrorMessage = "Error occurred while analyzing trip data." });
                    }

                    return Ok(analysisResult);
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { ErrorMessage = "Error occurred while Trip Analysis. " + ex.Message });
                }
            }

            return BadRequest();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="spmFile"></param>
        /// <param name="analysisRequestId"></param>
        /// <returns></returns>
        [HttpPost("upload-spm")]
        public async Task<IActionResult> UploadSPM(IFormFile spmFile, [FromQuery] string analysisRequestId)
        {
            if (spmFile == null || spmFile.Length == 0)
                return BadRequest("No file uploaded.");

            if (string.IsNullOrWhiteSpace(analysisRequestId))
                return BadRequest("Analysis Request Id is required.");

            var folderPath = GetSPMdirectoryPath(analysisRequestId);
            Directory.CreateDirectory(folderPath);

            var filePath = Path.Combine(folderPath, spmFile.FileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await spmFile.CopyToAsync(stream);

            return Ok(new { FileName = spmFile.FileName, Path = filePath });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="files"></param>
        /// <param name="categories"></param>
        /// <param name="analysisRequestId"></param>
        /// <returns></returns>
        [HttpPost("upload-master-files")]
        public async Task<IActionResult> UploadMasterFiles([FromForm] List<IFormFile> files, [FromForm] List<string> categories, [FromQuery] string analysisRequestId)
        {
            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                var category = categories.ElementAtOrDefault(i) ?? "Uncategorized";

                var folderPath = GetMasterFilePath(analysisRequestId, category);
                Directory.CreateDirectory(folderPath);

                var filePath = Path.Combine(folderPath, file.FileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);
            }

            return Ok(new { Message = string.Join("; ", files.Select(f => f.FileName).ToArray()) });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="tripData"></param>
        /// <returns></returns>
        [HttpPost("saveAnalysis")]
        public async Task<IActionResult> SaveAnalysisData(LocoTripAnalysisRequest tripData)
        {
            if (tripData != null && tripData.Id != null)
            {
                try
                {
                    var isSaved = await _repository.SaveTripAnalysisRequest(tripData);
                    if (isSaved)
                    {
                        var responseObj = new
                        {
                            Message = "Trip Analysis Request is submitted successfully!",
                            TripAnalysisRequestId = tripData.Id
                        };

                        return Ok(responseObj);
                    }
                    return StatusCode(500, new { ErrorMessage = "Error saving Trip Analysis Request to database." });
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { ErrorMessage = "Error saving Trip Analysis Request to database. " + ex.Message });
                }
            }

            return BadRequest();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="analysisRequestId"></param>
        /// <returns></returns>
        [HttpPost("upload-report")]
        public async Task<IActionResult> UploadReport(IFormFile pdfFile, [FromQuery] string analysisRequestId)
        {
            if (pdfFile == null || pdfFile.Length == 0)
                return BadRequest("No or empty file provided.");

            if (string.IsNullOrWhiteSpace(analysisRequestId))
                return BadRequest("Analysis Request Id is required.");

            var folderPath = GetReportsDirectoryPath(analysisRequestId);
            Directory.CreateDirectory(folderPath);

            var filePath = Path.Combine(folderPath, pdfFile.FileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await pdfFile.CopyToAsync(stream);

            return Ok(new { FileName = pdfFile.FileName, Path = filePath });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="analysisRequestId"></param>
        /// <returns></returns>
        [HttpGet("download-report")]
        public IActionResult DownloadAnalysisReport([FromQuery] string analysisRequestId)
        {
            var reports = Directory.GetFiles(GetReportsDirectoryPath(analysisRequestId));
            foreach (var fileName in reports)
            {
                if(System.IO.File.Exists(fileName))
                {
                    var fileInfo = new FileInfo(fileName);
                    var fs = new FileStream(fileName, FileMode.Open, FileAccess.Read);
                    return File(fs, "application/pdf", fileInfo.Name ?? analysisRequestId.Replace("-", string.Empty) + ".pdf");
                }
            }

            string filePath = Path.Combine(GetReportsDirectoryPath(analysisRequestId), analysisRequestId + ".pdf");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound($"No report file found for the request id {analysisRequestId}.");
            }

            return NoContent();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="analysisRequestId"></param>
        /// <returns></returns>
        [HttpGet("download-report-bytes")]
        public IActionResult DownloadAnalysisReportBytes([FromQuery] string analysisRequestId)
        {
            var reports = Directory.GetFiles(GetReportsDirectoryPath(analysisRequestId));
            foreach (var fileName in reports)
            {
                if (System.IO.File.Exists(fileName))
                {
                    var fileInfo = new FileInfo(fileName);
                    byte[] fileBytes = System.IO.File.ReadAllBytes(fileInfo.FullName);
                    return File(fileBytes, "application/pdf", fileName);
                }
            }

            return NoContent();
        }

        private string GetMasterFilePath(string analysisRequestId, string category)
        {
            return Path.Combine(MasterFilesUploadPath, analysisRequestId, category);
        }

        private string GetSPMdirectoryPath(string analysisRequestId)
        {
            return Path.Combine(SPMsFilesUploadPath, analysisRequestId);
        }

        private string GetReportsDirectoryPath(string analysisRequestId)
        {
            return Path.Combine(ReportsUploadPath, analysisRequestId);
        }
    }
}
