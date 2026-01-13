using Dapper;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using XDS.Reporting.API.Application.DTOs;
using XDS.Reporting.API.Application.DTOs.Requests;
using XDS.Reporting.API.Application.DTOs.Responses;
using XDS.Reporting.API.Application.Interfaces;
using XDS.Reporting.API.Application.Models;
using XDS.Reporting.API.Infrastructure.Data;
using XDS.Reporting.API.Shared;

namespace XDS.Reporting.API.Application.Services
{
    public class ReportService : IReportService
    {
        private readonly DapperContext _context;
      
        public ReportService(DapperContext context)
        {
             _context = context;
           
        }

        public async Task<AppUser?> LoginAsync(string email, string password, string? ipAddress = null, string? userAgent = null)
        {
            var sql = """
        SELECT * FROM AppUser 
        WHERE Email = @Email AND Password = @Password AND IsActive = 1
        """;

            using var conn = _context.CreateConnection();
            var user = await conn.QueryFirstOrDefaultAsync<AppUser>(sql, new { Email = email, Password = password });

            // LOG DANS TOUS LES CAS (succès ou échec)
            await LogLoginAttemptAsync(
                userId: user?.Id,
                email: email,
                role: user?.Role,
                ipAddress: ipAddress,
                userAgent: userAgent,
                success: user != null,
                failureReason: user == null ? "Email or passeword incorrect" : null
            );

            return user;
        }

        // LOG D'UN TENTATIVE DE CONNEXION
        public async Task LogLoginAttemptAsync(
            int? userId,
            string email,
            string? role,
            string? ipAddress,
            string? userAgent,
            bool success,
            string? failureReason)
        {
            var sql = """
        INSERT INTO UserLoginLog 
        (UserId, Email, Role, IpAddress, UserAgent, Success, FailureReason)
        VALUES 
        (@UserId, @Email, @Role, @IpAddress, @UserAgent, @Success, @FailureReason)
        """;

            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(sql, new
            {
                UserId = userId,
                Email = email,
                Role = role,
                IpAddress = ipAddress ?? "Inconnu",
                UserAgent = userAgent ?? "Inconnu",
                Success = success ? 1 : 0,
                FailureReason = failureReason
            });
        }

        // Retrieve SubscriberID and SubscriberName list
        public async Task<List<SubscriberList>> GetSubscriberListAsync()
        {
            var sql = """
                SELECT 
                    SubscriberID,
                    ISNULL(SubscriberName, 'Unknown') AS SubscriberName 
                    From Subscriber
                """;
            using var conn = _context.CreateConnection();
            return (await conn.QueryAsync<SubscriberList>(sql)).ToList();
        }


        // LOG DE LA DÉCONNEXION
        public async Task LogUserLogoutAsync(int userId)
        {
            var sql = """
        UPDATE UserLoginLog 
        SET LogoutDate = GETDATE() 
        WHERE Id = (
            SELECT TOP 1 Id 
            FROM UserLoginLog 
            WHERE UserId = @UserId 
              AND LogoutDate IS NULL 
            ORDER BY LoginDate DESC
        )
        """;

            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(sql, new { UserId = userId });
        }

        // RÉCUPÉRER LES LOGS (Admin seulement)
        public async Task<List<UserLoginLog>> GetLoginLogsAsync(
            DateTime? from = null,
            DateTime? to = null,
            int? userId = null,
            string? email = null)
        {
            var sql = """
        SELECT 
            Id, UserId, Email, Role, 
            LoginDate, LogoutDate, IpAddress, UserAgent, 
            Success, FailureReason
        FROM UserLoginLog
        WHERE (@From IS NULL OR LoginDate >= @From)
          AND (@To IS NULL OR LoginDate <= @To)
          AND (@UserId IS NULL OR UserId = @UserId)
          AND (@Email IS NULL OR Email LIKE '%' + @Email + '%')
        ORDER BY LoginDate DESC
        """;

            using var conn = _context.CreateConnection();
            return (await conn.QueryAsync<UserLoginLog>(sql, new { From = from, To = to, UserId = userId, Email = email })).ToList();
        }

        // Créer un utilisateur (Admin seulement)
        public async Task<int> CreateUserAsync(CreateUserRequest request)
        {
            // Vérification doublon email
            var checkSql = "SELECT COUNT(1) FROM AppUser WHERE Email = @Email";
            using var conn = _context.CreateConnection();
            var exists = await conn.ExecuteScalarAsync<int>(checkSql, new { request.Email });
            if (exists > 0)
                throw new Exception("This email existe already");

            var sql = """
        INSERT INTO AppUser (Email, Department, Role, Password, IsActive)
        VALUES (@Email, @Department, @Role, @Password, 1)
        """;

            return await conn.ExecuteAsync(sql, request);
        }

        // Liste tous les utilisateurs (Admin seulement)
        public async Task<List<AppUser>> GetAllUsersAsync()
        {
            var sql = """
        SELECT Id, Email, Department, Role, IsActive, CreatedDate 
        FROM AppUser 
        ORDER BY Department
        """;
            using var conn = _context.CreateConnection();
            return (await conn.QueryAsync<AppUser>(sql)).ToList();
        }
        // Mettre à jour un utilisateur (Admin seulement)
        public async Task UpdateUserAsync(int id, CreateUserRequest request)
        {
            var sql = """
        UPDATE AppUser 
        SET Email = @Email, 
            Department = @Department, 
            Role = @Role,
            Password = @Password
        WHERE Id = @Id
        """;
            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(sql, new { request.Email, request.Department, request.Role, request.Password, Id = id });
        }

        // Supprimer (désactiver)
        public async Task DeleteUserAsync(int id)
        {
            var sql = "UPDATE AppUser SET IsActive = 0 WHERE Id = @Id";
            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(sql, new { Id = id });
        }

        //        public async Task<UsageReportResponse> GetUsageReportAsync(
        //            DateTime startDate,
        //            DateTime endDate,
        //            string? subscriberName = null,
        //            string? productDesc = null,
        //            List<string>? enquirySources = null,
        //            string reportType = "summary",
        //            int page = 1,
        //            int pageSize = 1000)
        //        {
        //            reportType = reportType.ToLower();
        //            var isDetailed = reportType == "detailed";
        //            var skip = isDetailed ? (page - 1) * pageSize : 0;
        //            pageSize = isDetailed ? Math.Clamp(pageSize, 1, 1000) : 1000;
        //            var endDatePlusOne = endDate.AddDays(1);

        //            // === LOGIQUE ENQUIRYSOURCE (inchangée) ===
        //            var selectedSources = enquirySources?
        //                .Where(s => !string.IsNullOrWhiteSpace(s))
        //                .Select(s => s.Trim())
        //                .ToList() ?? new List<string>();

        //            var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Rest API", "Web Service" };
        //            var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Live Portal", "(Consumer & Mobile) LivePortal" };

        //            var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //            if (selectedSources.Any())
        //            {
        //                var normalized = selectedSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
        //                if (normalized.Overlaps(groupBackend)) allowedSources.UnionWith(groupBackend);
        //                if (normalized.Overlaps(groupPortal)) allowedSources.UnionWith(groupPortal);
        //            }

        //            var sourceFilter = allowedSources.Any() ? "," + string.Join(",", allowedSources) + "," : ",";

        //            // === LOGIQUE PRODUCTDESC : regroupement par catégorie ===
        //            var categoryMap = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        //{
        //    { "Consumer", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //        { "Consumer Basic Trace", "Consumer Basic Credit", "Consumer Detailed Credit" } },
        //    { "Commercial", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //        { "Commercial Basic Credit", "Commercial Detailed Credit" } },
        //    { "Mobile", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //        { "Mobile Loan" } }
        //};

        //            var allowedProducts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        //            bool isCategoryFilter = false;
        //            string categoryName = null;

        //            // Si productDesc est fourni et correspond à une catégorie → on filtre sur cette catégorie seulement
        //            if (!string.IsNullOrWhiteSpace(productDesc))
        //            {
        //                var trimmed = productDesc.Trim();
        //                if (categoryMap.TryGetValue(trimmed, out var products))
        //                {
        //                    allowedProducts.UnionWith(products);
        //                    isCategoryFilter = true;
        //                    categoryName = trimmed;
        //                }
        //                else
        //                {
        //                    // Recherche libre (LIKE)
        //                    allowedProducts.Add(trimmed);
        //                }
        //            }
        //            else
        //            {
        //                // === NOUVEAU : par défaut (pas de filtre), on regroupe TOUT par catégorie ===
        //                isCategoryFilter = true;
        //                categoryName = null; // On utilisera le CASE pour mapper chaque produit à sa catégorie
        //            }

        //            var productFilter = allowedProducts.Any()
        //                ? "," + string.Join(",", allowedProducts.Select(p => p.Replace("'", "''"))) + ","
        //                : ",";

        //            var sql = """
        //-- 1. Adresse physique
        //DECLARE @Address NVARCHAR(500) = 'N/A';
        //IF @SubscriberName IS NOT NULL
        //BEGIN
        //    SELECT TOP 1 @Address = ISNULL(CompanyPhysicalAddress1, 'N/A')
        //    FROM Subscriber
        //    WHERE SubscriberName LIKE '%' + @SubscriberName + '%'
        //       OR AuthenticationSubscriberName LIKE '%' + @SubscriberName + '%';
        //END

        //-- 2. Total records
        //DECLARE @TotalRecords INT;
        //SELECT @TotalRecords = COUNT(*)
        //FROM SubscriberEnquiry se
        //INNER JOIN Product p ON se.ProductID = p.ProductID
        //WHERE se.SubscriberEnquiryDate >= @StartDate
        //  AND se.SubscriberEnquiryDate < @EndDatePlusOne
        //  AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
        //  AND (
        //      @ProductDesc IS NULL 
        //      OR @ProductFilter = ','
        //      OR CHARINDEX(',' + p.ProductDesc + ',', @ProductFilter) > 0
        //      OR p.ProductDesc LIKE '%' + @ProductDesc + '%'
        //  )
        //  AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        //  AND se.EnquiryStatusInd != 'D'
        //  AND ISNULL(se.EnquiryReason, '') <> 'TEST';

        //-- 3. Données selon le type
        //{0}

        //-- 4. Métadonnées
        //SELECT @Address AS companyPhysicalAddress1, @TotalRecords AS totalRecords;
        //""";

        //            string dataQuery = isDetailed ? """
        //    -- Mode detailed : lignes individuelles (même si regroupement par défaut)
        //    SELECT
        //        se.SubscriberEnquiryDate AS enquiryDate,
        //        ISNULL(se.SubscriberName, 'Unknown') AS subscriberName,
        //        ISNULL(p.ProductDesc, 'Unknown') AS productDesc,
        //        -- ... le reste inchangé
        //    FROM SubscriberEnquiry se
        //    INNER JOIN Product p ON se.ProductID = p.ProductID
        //    WHERE ...
        //    -- (conditions filtre inchangées)
        //    ORDER BY se.SubscriberEnquiryDate DESC
        //    OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;
        //    """ : """
        //    -- Mode summary : regroupement par catégorie (par défaut ou si filtre catégorie)
        //    SELECT
        //        CASE
        //            WHEN p.ProductDesc IN ('Consumer Basic Trace', 'Consumer Basic Credit', 'Consumer Detailed Credit') THEN 'Consumer'
        //            WHEN p.ProductDesc IN ('Commercial Basic Credit', 'Commercial Detailed Credit') THEN 'Commercial'
        //            WHEN p.ProductDesc = 'Mobile Loan' THEN 'Mobile'
        //            ELSE ISNULL(p.ProductDesc, 'Unknown Product')  -- pour les produits non mappés
        //        END AS productDesc,
        //        COUNT(*) AS searchCount
        //    FROM SubscriberEnquiry se
        //    INNER JOIN Product p ON se.ProductID = p.ProductID
        //    WHERE se.SubscriberEnquiryDate >= @StartDate
        //      AND se.SubscriberEnquiryDate < @EndDatePlusOne
        //      AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
        //      AND (
        //          @ProductDesc IS NULL 
        //          OR @ProductFilter = ','
        //          OR CHARINDEX(',' + p.ProductDesc + ',', @ProductFilter) > 0
        //          OR p.ProductDesc LIKE '%' + @ProductDesc + '%'
        //      )
        //      AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        //      AND se.EnquiryStatusInd != 'D'
        //      AND ISNULL(se.EnquiryReason, '') <> 'TEST'
        //    GROUP BY
        //        CASE
        //            WHEN p.ProductDesc IN ('Consumer Basic Trace', 'Consumer Basic Credit', 'Consumer Detailed Credit') THEN 'Consumer'
        //            WHEN p.ProductDesc IN ('Commercial Basic Credit', 'Commercial Detailed Credit') THEN 'Commercial'
        //            WHEN p.ProductDesc = 'Mobile Loan' THEN 'Mobile'
        //            ELSE ISNULL(p.ProductDesc, 'Unknown Product')
        //        END
        //    ORDER BY searchCount DESC;
        //    """;

        //            sql = string.Format(sql, dataQuery);

        //            using var conn = _context.CreateConnection();
        //            using var multi = await conn.QueryMultipleAsync(sql, new
        //            {
        //                StartDate = startDate,
        //                EndDatePlusOne = endDatePlusOne,
        //                SubscriberName = subscriberName?.Trim(),
        //                ProductDesc = productDesc?.Trim(),
        //                ProductFilter = productFilter,
        //                SourceFilter = sourceFilter,
        //                //IsCategoryFilter = isCategoryFilter ? 1 : 0,
        //                //CategoryName = categoryName,   // "Consumer", "Commercial", "Mobile" ou null
        //                Skip = skip,
        //                PageSize = pageSize
        //            });

        //            var data = (await multi.ReadAsync<UsageReportItem>()).ToList();
        //            var meta = await multi.ReadSingleOrDefaultAsync<dynamic>();
        //            var address = meta?.companyPhysicalAddress1?.ToString() ?? "N/A";
        //            var totalRecords = (int?)meta?.totalRecords ?? 0;

        //            if (data.Any())
        //            {
        //                data.Add(new UsageReportItem
        //                {
        //                    productDesc = "TOTAL",
        //                    searchCount = totalRecords
        //                });
        //            }

        //            return new UsageReportResponse
        //            {
        //                startDate = startDate,
        //                endDate = endDate,
        //                subscriberName = subscriberName ?? "All Subscribers",
        //                companyPhysicalAddress1 = address,
        //                reportType = isDetailed ? "detailed" : "summary",
        //                pagination = isDetailed ? new PaginationDto
        //                {
        //                    Page = page,
        //                    PageSize = pageSize,
        //                    TotalRecords = totalRecords,
        //                } : null,
        //                data = data
        //            };
        //        }


        // Usage Report with intelligent EnquirySource and ProductDesc filtering

        public async Task<UsageReportResponse> GetUsageReportAsync(
    DateTime startDate,
    DateTime endDate,
    string? subscriberName = null,
    string? productDesc = null,
    List<string>? enquirySources = null,
    string reportType = "summary",
    int page = 1,
    int pageSize = 100)
        {
            reportType = reportType.ToLower();
            var isDetailed = reportType == "detailed";
            var skip = isDetailed ? (page - 1) * pageSize : 0;
            pageSize = isDetailed ? Math.Clamp(pageSize, 1, 1000) : 1000;
            var endDatePlusOne = endDate.AddDays(1);

            // =========================
            // LOGIQUE ENQUIRY SOURCE (INCHANGÉE)
            // =========================
            var selectedSources = enquirySources?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList() ?? new();

            var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Rest API", "Web Service" };

            var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Live Portal", "(Consumer & Mobile) LivePortal" };

            var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (selectedSources.Any())
            {
                if (selectedSources.Any(s => groupBackend.Contains(s)))
                    allowedSources.UnionWith(groupBackend);

                if (selectedSources.Any(s => groupPortal.Contains(s)))
                    allowedSources.UnionWith(groupPortal);
            }

            var sourceFilter = allowedSources.Any()
                ? "," + string.Join(",", allowedSources) + ","
                : ",";

            using var conn = _context.CreateConnection();

            // =========================
            // 1️⃣ Adresse physique
            // =========================
            var addressSql = """
        SELECT TOP 1 CompanyPhysicalAddress1
        FROM vw_SubscriberAddress
        WHERE @SubscriberName IS NOT NULL
          AND (SubscriberName LIKE '%' + @SubscriberName + '%'
               OR AuthenticationSubscriberName LIKE '%' + @SubscriberName + '%')
    """;

            var address = await conn.QueryFirstOrDefaultAsync<string>(
                addressSql,
                new { SubscriberName = subscriberName }
            ) ?? "N/A";

            // =========================
            // 2️⃣ Total records
            // =========================
            var totalSql = """
        SELECT COUNT(*)
        FROM vw_SubscriberEnquiryBase
        WHERE SubscriberEnquiryDate >= @StartDate
          AND SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SourceFilter = ','
               OR CHARINDEX(',' + LTRIM(RTRIM(EnquirySource)) + ',', @SourceFilter) > 0)
    """;

            var totalRecords = await conn.ExecuteScalarAsync<int>(
                totalSql,
                new
                {
                    StartDate = startDate,
                    EndDatePlusOne = endDatePlusOne,
                    SubscriberName = subscriberName,
                    SourceFilter = sourceFilter
                });

            // =========================
            // 3️⃣ Données (DETAIL / SUMMARY)
            // =========================
            List<UsageReportItem> data;

            if (isDetailed)
            {
                var detailSql = """
            SELECT
                SubscriberEnquiryDate AS enquiryDate,
                SubscriberName AS subscriberName,
                ProductDesc AS productDesc,
                SystemUser AS systemUser,
                EnquiryReason AS enquiryReason,
                EnquirySource AS enquirySource,
                SearchInput AS searchInput,
                IDNo AS idNo,
                Surname AS surname,
                FirstName AS firstName,
                TelephoneNo AS telephoneNo,
                AccountNo AS accountNo,
                SubscriberReference AS subscriberReference
            FROM vw_SubscriberEnquiryBase
            WHERE SubscriberEnquiryDate >= @StartDate
              AND SubscriberEnquiryDate < @EndDatePlusOne
              AND (@SubscriberName IS NULL OR SubscriberName LIKE '%' + @SubscriberName + '%')
              AND (@SourceFilter = ','
                   OR CHARINDEX(',' + LTRIM(RTRIM(EnquirySource)) + ',', @SourceFilter) > 0)
            ORDER BY SubscriberEnquiryDate DESC
            OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY
        """;

                data = (await conn.QueryAsync<UsageReportItem>(
                    detailSql,
                    new
                    {
                        StartDate = startDate,
                        EndDatePlusOne = endDatePlusOne,
                        SubscriberName = subscriberName,
                        SourceFilter = sourceFilter,
                        Skip = skip,
                        PageSize = pageSize
                    })).ToList();
            }
            else
            {
                var summarySql = """
            SELECT
                ProductCategory AS productDesc,
                COUNT(*) AS searchCount
            FROM vw_SubscriberEnquiryByCategory
            WHERE SubscriberEnquiryDate >= @StartDate
              AND SubscriberEnquiryDate < @EndDatePlusOne
            GROUP BY ProductCategory
            ORDER BY searchCount DESC
        """;

                data = (await conn.QueryAsync<UsageReportItem>(
                    summarySql,
                    new
                    {
                        StartDate = startDate,
                        EndDatePlusOne = endDatePlusOne
                    })).ToList();
            }

            // =========================
            // 4️⃣ TOTAL (ligne finale)
            // =========================
            if (data.Any())
            {
                data.Add(new UsageReportItem
                {
                    productDesc = "TOTAL",
                    searchCount = totalRecords
                });
            }

            // =========================
            // 5️⃣ Réponse finale
            // =========================
            return new UsageReportResponse
            {
                startDate = startDate,
                endDate = endDate,
                subscriberName = subscriberName ?? "All Subscribers",
                companyPhysicalAddress1 = address,
                reportType = isDetailed ? "detailed" : "summary",
                pagination = isDetailed
                    ? new PaginationDto
                    {
                        Page = page,
                        PageSize = pageSize,
                        TotalRecords = totalRecords
                    }
                    : null,
                data = data
            };

        }

        //public async Task<UsageReportResponse> GetUsageReportAsync(
        //    DateTime startDate,
        //    DateTime endDate,
        //    string? subscriberName = null,
        //    string? productDesc = null,
        //    List<string>? enquirySources = null,
        //    string reportType = "summary",
        //    int page = 1,
        //    int pageSize = 1000)
        //{
        //    reportType = reportType.ToLower();
        //    var isDetailed = reportType == "detailed";
        //    var skip = isDetailed ? (page - 1) * pageSize : 0;
        //    pageSize = isDetailed ? Math.Clamp(pageSize, 1, 1000) : 1000;
        //    var endDatePlusOne = endDate.AddDays(1);

        //    // === LOGIQUE ENQUIRYSOURCE (inchangée – parfaite) ===
        //    var selectedSources = enquirySources?
        //        .Where(s => !string.IsNullOrWhiteSpace(s))
        //        .Select(s => s.Trim())
        //        .ToList() ?? new List<string>();

        //    var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Rest API", "Web Service" };
        //    var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Live Portal", "(Consumer & Mobile) LivePortal" };

        //    var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //    if (selectedSources.Any())
        //    {
        //        var normalized = selectedSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
        //        if (normalized.Overlaps(groupBackend)) allowedSources.UnionWith(groupBackend);
        //        if (normalized.Overlaps(groupPortal)) allowedSources.UnionWith(groupPortal);
        //    }

        //    var sourceFilter = allowedSources.Any() ? "," + string.Join(",", allowedSources) + "," : ",";

        //    // === LOGIQUE PRODUCTDESC : regroupement par catégorie ===
        //    var categoryMap = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        //    {
        //        { "Consumer", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //            { "Consumer Basic Trace", "Consumer Basic Credit", "Consumer Detailed Credit" } },
        //        { "Commercial", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //            { "Commercial Basic Credit", "Commercial Detailed Credit" } },
        //        { "Mobile", new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        //            { "Mobile Loan" } }
        //    };

        //    var allowedProducts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //    bool isCategoryFilter = false;
        //    string categoryName = null;

        //    if (!string.IsNullOrWhiteSpace(productDesc))
        //    {
        //        var trimmed = productDesc.Trim();
        //        if (categoryMap.TryGetValue(trimmed, out var products))
        //        {
        //            // C'est une catégorie → regrouper
        //            allowedProducts.UnionWith(products);
        //            isCategoryFilter = true;
        //            categoryName = trimmed;
        //        }
        //        else
        //        {
        //            // Recherche libre
        //            allowedProducts.Add(trimmed);
        //        }
        //    }
        //    else
        //    {
        //        // Par défaut (pas de filtre) : regrouper par catégorie
        //        isCategoryFilter = true;
        //        categoryName = null; // Utiliser le CASE pour mapper
        //    }

        //    var productFilter = allowedProducts.Any()
        //        ? "," + string.Join(",", allowedProducts.Select(p => p.Replace("'", "''"))) + ","
        //        : ",";

        //    var sql = """
        //-- 1. Adresse physique
        //DECLARE @Address NVARCHAR(500) = 'N/A';
        //IF @SubscriberName IS NOT NULL
        //BEGIN
        //    SELECT TOP 1 @Address = ISNULL(CompanyPhysicalAddress1, 'N/A')
        //    FROM Subscriber
        //    WHERE SubscriberName LIKE '%' + @SubscriberName + '%'
        //       OR AuthenticationSubscriberName LIKE '%' + @SubscriberName + '%';
        //END

        //-- 2. Total records
        //DECLARE @TotalRecords INT;
        //SELECT @TotalRecords = COUNT(*)
        //FROM SubscriberEnquiry se
        //INNER JOIN Product p ON se.ProductID = p.ProductID
        //WHERE se.SubscriberEnquiryDate >= @StartDate
        //  AND se.SubscriberEnquiryDate < @EndDatePlusOne
        //  AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
        //  AND (
        //      @ProductDesc IS NULL 
        //      OR @ProductFilter = ','
        //      OR CHARINDEX(',' + p.ProductDesc + ',', @ProductFilter) > 0
        //      OR p.ProductDesc LIKE '%' + @ProductDesc + '%'
        //  )
        //  AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        //  AND se.EnquiryStatusInd != 'D'
        //  AND ISNULL(se.EnquiryReason, '') <> 'TEST';

        //-- 3. Données selon le type
        //{0}

        //-- 4. Métadonnées
        //SELECT @Address AS companyPhysicalAddress1, @TotalRecords AS totalRecords;
        //""";

        //    string dataQuery = isDetailed ? """
        //        SELECT
        //            se.SubscriberEnquiryDate AS enquiryDate,
        //            ISNULL(se.SubscriberName, 'Unknown') AS subscriberName,
        //            ISNULL(p.ProductDesc, 'Unknown') AS productDesc,
        //            ISNULL(se.SystemUser, '') AS systemUser,
        //            ISNULL(se.EnquiryReason, '') AS enquiryReason,
        //            ISNULL(se.EnquirySource, '') AS enquirySource,
        //            ISNULL(se.SearchInput, '') AS searchInput,
        //            ISNULL(se.IDNo, '') AS idNo,
        //            ISNULL(se.Surname, 'N/A') AS surname,
        //            ISNULL(se.FirstName, 'N/A') AS firstName,
        //            ISNULL(se.TelephoneNo, '') AS telephoneNo,
        //            ISNULL(se.AccountNo, '') AS accountNo,
        //            ISNULL(se.SubscriberReference, '') AS subscriberReference
        //        FROM SubscriberEnquiry se
        //        INNER JOIN Product p ON se.ProductID = p.ProductID
        //        WHERE se.SubscriberEnquiryDate >= @StartDate
        //          AND se.SubscriberEnquiryDate < @EndDatePlusOne
        //          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
        //          AND (
        //              @ProductDesc IS NULL 
        //              OR @ProductFilter = ','
        //              OR CHARINDEX(',' + p.ProductDesc + ',', @ProductFilter) > 0
        //              OR p.ProductDesc LIKE '%' + @ProductDesc + '%'
        //          )
        //          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        //          AND se.EnquiryStatusInd != 'D'
        //          AND ISNULL(se.EnquiryReason, '') <> 'TEST'
        //        ORDER BY se.SubscriberEnquiryDate DESC
        //        OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;
        //        """ : """
        //        SELECT
        //            CASE 
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc IN ('Consumer Basic Trace', 'Consumer Basic Credit', 'Consumer Detailed Credit') THEN 'Consumer'
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc IN ('Commercial Basic Credit', 'Commercial Detailed Credit') THEN 'Commercial'
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc = 'Mobile Loan' THEN 'Mobile'
        //                ELSE ISNULL(p.ProductDesc, 'Unknown Product')
        //            END AS productDesc,
        //            COUNT(*) AS searchCount
        //        FROM SubscriberEnquiry se
        //        INNER JOIN Product p ON se.ProductID = p.ProductID
        //        WHERE se.SubscriberEnquiryDate >= @StartDate
        //          AND se.SubscriberEnquiryDate < @EndDatePlusOne
        //          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
        //          AND (
        //              @ProductDesc IS NULL 
        //              OR @ProductFilter = ','
        //              OR CHARINDEX(',' + p.ProductDesc + ',', @ProductFilter) > 0
        //              OR p.ProductDesc LIKE '%' + @ProductDesc + '%'
        //          )
        //          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        //          AND se.EnquiryStatusInd != 'D'
        //          AND ISNULL(se.EnquiryReason, '') <> 'TEST'
        //        GROUP BY 
        //            CASE 
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc IN ('Consumer Basic Trace', 'Consumer Basic Credit', 'Consumer Detailed Credit') THEN 'Consumer'
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc IN ('Commercial Basic Credit', 'Commercial Detailed Credit') THEN 'Commercial'
        //                WHEN @IsCategoryFilter = 1 AND p.ProductDesc = 'Mobile Loan' THEN 'Mobile'
        //                ELSE ISNULL(p.ProductDesc, 'Unknown Product')
        //            END
        //        ORDER BY searchCount DESC;
        //        """;

        //    sql = string.Format(sql, dataQuery);

        //    using var conn = _context.CreateConnection();
        //    using var multi = await conn.QueryMultipleAsync(sql, new
        //    {
        //        StartDate = startDate,
        //        EndDatePlusOne = endDatePlusOne,
        //        SubscriberName = subscriberName?.Trim(),
        //        ProductDesc = productDesc?.Trim(),
        //        ProductFilter = productFilter,
        //        SourceFilter = sourceFilter,
        //        IsCategoryFilter = isCategoryFilter ? 1 : 0,  // 1 si catégorie active (y compris par défaut)
        //        Skip = skip,
        //        PageSize = pageSize
        //    });

        //    var data = (await multi.ReadAsync<UsageReportItem>()).ToList();
        //    var meta = await multi.ReadSingleOrDefaultAsync<dynamic>();
        //    var address = meta?.companyPhysicalAddress1?.ToString() ?? "N/A";
        //    var totalRecords = (int?)meta?.totalRecords ?? 0;

        //    if (data.Any())
        //    {
        //        data.Add(new UsageReportItem
        //        {
        //            productDesc = "TOTAL",
        //            searchCount = totalRecords
        //        });
        //    }

        //    return new UsageReportResponse
        //    {
        //        startDate = startDate,
        //        endDate = endDate,
        //        subscriberName = subscriberName ?? "All Subscribers",
        //        companyPhysicalAddress1 = address,
        //        reportType = isDetailed ? "detailed" : "summary",
        //        pagination = isDetailed ? new PaginationDto
        //        {
        //            Page = page,
        //            PageSize = pageSize,
        //            TotalRecords = totalRecords,
        //        } : null,
        //        data = data
        //    };
        //}

        //Detailed Advanced Report
        public async Task<EnquiryDetailResponse> GetEnquiryDetailAdvancedAsync(AdvancedReportRequest r)
        {
            var skip = (r.Page - 1) * r.PageSize;
            var endDatePlusOne = r.EndDate.AddDays(1);

            // === LOGIQUE DES SOURCES (inchangée – parfaite) ===
            var selectedSources = r.EnquirySource?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList() ?? new List<string>();

            var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Rest API", "Web Service" };
            var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Live Portal", "(Consumer & Mobile) LivePortal" };
            var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (selectedSources.Any())
            {
                var normalized = selectedSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (normalized.Overlaps(groupBackend)) allowedSources.UnionWith(groupBackend);
                if (normalized.Overlaps(groupPortal)) allowedSources.UnionWith(groupPortal);
            }

            var sourceFilter = allowedSources.Any() ? "," + string.Join(",", allowedSources) + "," : ",";

            var param = new
            {
                r.StartDate,
                EndDatePlusOne = endDatePlusOne,
                r.SubscriberName,
                r.SubscriberId,
                //r.EnquirySource,//I add because of the billing
                r.ProductId,
                r.ProductDesc,
                r.SystemUser,
                r.SystemUserId,
                r.EnquiryReason,
                r.SearchInput,
                r.SearchIdentity,
                r.EnquiryStatus,
                SourceFilter = sourceFilter,
                Skip = skip,
                PageSize = r.PageSize
            };

            var sql = """
        DECLARE @Address NVARCHAR(200) = 'N/A';
        IF @SubscriberName IS NOT NULL OR @SubscriberId IS NOT NULL
        BEGIN
            SELECT TOP 1 @Address = ISNULL(CompanyPhysicalAddress1, 'N/A')
            FROM Subscriber
            WHERE (@SubscriberName IS NULL OR SubscriberName LIKE '%' + @SubscriberName + '%')
               OR (@SubscriberName IS NULL OR AuthenticationSubscriberName LIKE '%' + @SubscriberName + '%')
               OR (@SubscriberId IS NULL OR SubscriberID = @SubscriberId);
        END

        DECLARE @TotalRecords INT;
        SELECT @TotalRecords = COUNT(*)
        FROM SubscriberEnquiry se WITH (NOLOCK)
        INNER JOIN Subscriber s WITH (NOLOCK) ON se.SubscriberID = s.SubscriberID
        INNER JOIN Product p ON se.ProductID = p.ProductID
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SubscriberId IS NULL OR se.SubscriberID = @SubscriberId)
          AND (@ProductId IS NULL OR se.ProductID = @ProductId)
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
          AND (@SystemUser IS NULL OR se.SystemUser LIKE '%' + @SystemUser + '%')
          AND (@SystemUserId IS NULL OR se.SystemUserID = @SystemUserId)
          AND (@EnquiryReason IS NULL OR se.EnquiryReason LIKE '%' + @EnquiryReason + '%')
          -- I have because  of the Billing
          -- AND (@EnquirySource IS NULL OR se.EnquirySource LIKE '%' + @EnquirySource + '%')
          AND (@SearchInput IS NULL OR se.SearchInput LIKE '%' + @SearchInput + '%')
          AND (@SearchIdentity IS NULL OR se.SearchIdentity LIKE '%' + @SearchIdentity + '%')
          AND (@EnquiryStatus IS NULL OR (@EnquiryStatus = 'Complete' AND se.EnquiryStatusInd != 'P') OR (@EnquiryStatus = 'Pending' AND se.EnquiryStatusInd = 'P'))
          AND se.EnquiryReason <> 'TEST'
          AND se.EnquiryStatusInd <> 'D'
          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0);

        -- 1. DETAIL CLASSIC
        SELECT
            REPLACE(CAST(se.SubscriberID AS VARCHAR(20)), ',', '') AS SubscriberID,
            REPLACE(CAST(se.SubscriberEnquiryID AS VARCHAR(20)), ',', '') AS EnquiryID,
            REPLACE(ISNULL(se.SubscriberName, ''), ',', '') AS SubscriberName,
            '' AS SubCategory,
            ISNULL(s.SubCategoryCode, '') AS SubCategoryCode,
            REPLACE(ISNULL(se.SystemUserID, ''), ',', '') AS SystemUserID,
            REPLACE(ISNULL(se.SystemUser, ''), ',', '') AS SystemUser,
            REPLACE(ISNULL(se.EnquiryReason, ''), ',', '') AS EnquiryReason,
            -- For the billing to
            -- REPLACE(ISNULL(se.EnquirySource, ''), ',', '') AS EnquirySource,
            se.SubscriberEnquiryDate,
            REPLACE(ISNULL(p.ProductDesc, ''), ',', '') AS ProductDesc,
            REPLACE(ISNULL(se.SearchIdentity, ''), ',', '') AS SearchIdentity,
            REPLACE(ISNULL(se.SearchInput, ''), ',', '') AS SearchInput,
            CASE WHEN se.ProductID IN (43,44,45) THEN 'Consumer'
                 WHEN se.ProductID IN (46,47) THEN 'Commercial'
                 WHEN se.ProductID = 49 THEN 'Mobile'
                 ELSE 'None' END AS ProductCategory,
            ISNULL(se.EnquirySource, '') AS EnquirySource,
            CASE WHEN se.EnquiryStatusInd = 'P' THEN 'Pending' ELSE 'Complete' END AS EnquiryStatus
        FROM SubscriberEnquiry se WITH (NOLOCK)
        INNER JOIN Subscriber s WITH (NOLOCK) ON se.SubscriberID = s.SubscriberID
        INNER JOIN Product p ON se.ProductID = p.ProductID
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SubscriberId IS NULL OR se.SubscriberID = @SubscriberId)
          AND (@ProductId IS NULL OR se.ProductID = @ProductId)
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
          AND (@SystemUser IS NULL OR se.SystemUser LIKE '%' + @SystemUser + '%')
          AND (@SystemUserId IS NULL OR se.SystemUserID = @SystemUserId)
          AND (@EnquiryReason IS NULL OR se.EnquiryReason LIKE '%' + @EnquiryReason + '%')
          -- I have because because of the Billing
          -- AND (@EnquirySource IS NULL OR se.EnquirySource LIKE '%' + @EnquirySource + '%')
          AND (@SearchInput IS NULL OR se.SearchInput LIKE '%' + @SearchInput + '%')
          AND (@SearchIdentity IS NULL OR se.SearchIdentity LIKE '%' + @SearchIdentity + '%')
          AND (@EnquiryStatus IS NULL OR (@EnquiryStatus = 'Complete' AND se.EnquiryStatusInd != 'P') OR (@EnquiryStatus = 'Pending' AND se.EnquiryStatusInd = 'P'))
          AND se.EnquiryReason <> 'TEST'
          AND se.EnquiryStatusInd <> 'D'
          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        ORDER BY se.SubscriberEnquiryDate DESC
        OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- 2. THE NEW BLOCK: searchCount by product (in the same period and with the same filter)
        SELECT 
            p.ProductDesc,
            COUNT(*) AS SearchCount
        FROM SubscriberEnquiry se WITH (NOLOCK)
        INNER JOIN Product p ON se.ProductID = p.ProductID
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SubscriberId IS NULL OR se.SubscriberID = @SubscriberId)
          AND (@ProductId IS NULL OR se.ProductID = @ProductId)
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
          AND (@SystemUser IS NULL OR se.SystemUser LIKE '%' + @SystemUser + '%')
          AND (@SystemUserId IS NULL OR se.SystemUserID = @SystemUserId)
          AND (@EnquiryReason IS NULL OR se.EnquiryReason LIKE '%' + @EnquiryReason + '%')
          -- I have because because of the Billing
          -- AND (@EnquirySource IS NULL OR se.EnquirySource LIKE '%' + @EnquirySource + '%')
          AND (@SearchInput IS NULL OR se.SearchInput LIKE '%' + @SearchInput + '%')
          AND (@SearchIdentity IS NULL OR se.SearchIdentity LIKE '%' + @SearchIdentity + '%')
          AND (@EnquiryStatus IS NULL OR (@EnquiryStatus = 'Complete' AND se.EnquiryStatusInd != 'P') OR (@EnquiryStatus = 'Pending' AND se.EnquiryStatusInd = 'P'))
          AND se.EnquiryReason <> 'TEST'
          AND se.EnquiryStatusInd <> 'D'
          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        GROUP BY p.ProductDesc
        ORDER BY SearchCount DESC;

        -- 3. Metadata.
        SELECT @Address AS CompanyPhysicalAddress1, @TotalRecords AS TotalRecords;
    """;

            using var conn = _context.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(sql, param);

            var data = (await multi.ReadAsync<EnquiryDetailItem>()).ToList();
            var summary = (await multi.ReadAsync<ProductSearchSummary>()).ToList(); // ← NEW DTO
            var meta = await multi.ReadSingleAsync<dynamic>();

            return new EnquiryDetailResponse
            {
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                SubscriberName = r.SubscriberName,
                CompanyPhysicalAddress1 = meta.CompanyPhysicalAddress1 ?? "N/A",
                Pagination = new PaginationDto
                {
                    Page = r.Page,
                    PageSize = r.PageSize,
                    TotalRecords = meta.TotalRecords
                },
                Data = data,
                ProductSummary = summary  // ← THE NEW FIELD WITH searchCount !
            };
        }


        public async Task<EnquirySourceStatsResponse> GetEnquirySourceStatsByDateRangeAsync(
    DateTime startDate,
    DateTime endDate,
    List<string>? selectedSources = null)
        {
            var endDatePlusOne = endDate.AddDays(1);

            // DÉFINIR LES GROUPES OFFICIELS
            var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Rest API",
            "Web Service"
        };

            var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Live Portal",
            "(Consumer & Mobile) LivePortal"
        };

            // SI L'UTILISATEUR A COCHÉ AU MOINS UNE SOURCE → ON APPLIQUE LA LOGIQUE MAGIQUE
            if (selectedSources != null && selectedSources.Any(s => !string.IsNullOrWhiteSpace(s)))
            {
                var normalized = selectedSources
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                bool hasBackend = normalized.Overlaps(groupBackend);
                bool hasPortal = normalized.Overlaps(groupPortal);

                // ON CONSTRUIT LA LISTE À FILTRER
                var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (hasBackend) allowedSources.UnionWith(groupBackend);
                if (hasPortal) allowedSources.UnionWith(groupPortal);

                // ON CRÉE LE FILTRE SQL
                var sourceFilter = "," + string.Join(",", allowedSources) + ",";

                var sqlWithFilter = """
                SELECT 
                    ISNULL(EnquirySource, 'Unknown') AS EnquirySource,
                    
                    COUNT(*) AS NumberOfEnquiries
                FROM SubscriberEnquiry
                WHERE SubscriberEnquiryDate >= @StartDate
                  AND SubscriberEnquiryDate < @EndDatePlusOne
                  AND EnquiryReason <> 'TEST'
                  AND EnquiryStatusInd <> 'D'
                  AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(EnquirySource)) + ',', @SourceFilter) > 0)
                GROUP BY EnquirySource
                ORDER BY NumberOfEnquiries DESC;
            """;

                using var conn = _context.CreateConnection();
                var results = (await conn.QueryAsync<EnquirySourceStatsItem>(sqlWithFilter, new
                {
                    StartDate = startDate,
                    EndDatePlusOne = endDatePlusOne,
                    SourceFilter = sourceFilter
                })).ToList();

                return new EnquirySourceStatsResponse
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    Data = results
                };
            }

            // SINON : TOUT AFFICHER (comportement par défaut)
            var sqlAll = """
            SELECT 
                ISNULL(EnquirySource, 'Unknown') AS EnquirySource,
                
                COUNT(*) AS NumberOfEnquiries
            FROM SubscriberEnquiry
            WHERE SubscriberEnquiryDate >= @StartDate
              AND SubscriberEnquiryDate < @EndDatePlusOne
              AND EnquiryReason <> 'TEST'
              AND EnquiryStatusInd <> 'D'
            GROUP BY EnquirySource
            ORDER BY NumberOfEnquiries DESC;
        """;

            using var conn2 = _context.CreateConnection();
            var allResults = (await conn2.QueryAsync<EnquirySourceStatsItem>(sqlAll, new
            {
                StartDate = startDate,
                EndDatePlusOne = endDatePlusOne
            })).ToList();

            return new EnquirySourceStatsResponse
            {
                StartDate = startDate,
                EndDate = endDate,
                Data = allResults
            };
        }

        public async Task<EnquiryDetailResponse> GetEnquiryDetailBySourceAsync(AdvancedReportRequest r)  // Tu réutilises ton même request DTO → parfait
        {
            var skip = (r.Page - 1) * r.PageSize;
            var endDatePlusOne = r.EndDate.AddDays(1);

            // === LOGIQUE MAGIQUE DES SOURCES – COMME TOUJOURS ===
            var selectedSources = r.EnquirySource?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList() ?? new List<string>();

            var groupBackend = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Rest API", "Web Service" };
            var groupPortal = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Live Portal", "(Consumer & Mobile) LivePortal" };
            var allowedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (selectedSources.Any())
            {
                var normalized = selectedSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (normalized.Overlaps(groupBackend)) allowedSources.UnionWith(groupBackend);
                if (normalized.Overlaps(groupPortal)) allowedSources.UnionWith(groupPortal);
            }

            var sourceFilter = allowedSources.Any() ? "," + string.Join(",", allowedSources) + "," : ",";

            var param = new
            {
                StartDate = r.StartDate,
                EndDatePlusOne = endDatePlusOne,
                r.SubscriberName,
                r.SubscriberId,
                r.ProductId,
                r.ProductDesc,
                SubCategoryCode = string.IsNullOrWhiteSpace(r.SubCategoryCode) ? null : r.SubCategoryCode.Trim(),
                r.SystemUser,
                r.SystemUserId,
                r.EnquiryReason,
                r.SearchInput,
                r.SearchIdentity,
                r.EnquiryStatus,
                SourceFilter = sourceFilter,
                Skip = skip,
                PageSize = r.PageSize
            };

            var sql = """
        DECLARE @TotalRecords INT;
        SELECT @TotalRecords = COUNT(*)
        FROM SubscriberEnquiry se WITH (NOLOCK)
        INNER JOIN Subscriber s WITH (NOLOCK) ON se.SubscriberID = s.SubscriberID
        INNER JOIN Product p ON se.ProductID = p.ProductID
        LEFT JOIN SubCategory sc ON s.SubCategoryCode = sc.SubCategoryCode  -- LEFT pour garder les 2 lignes orphelines si besoin
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SubscriberId IS NULL OR se.SubscriberID = @SubscriberId)
          AND (@ProductId IS NULL OR se.ProductID = @ProductId)
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
          AND (@SubCategoryCode IS NULL OR LTRIM(RTRIM(s.SubCategoryCode)) = @SubCategoryCode)
          AND (@SystemUser IS NULL OR se.SystemUser LIKE '%' + @SystemUser + '%')
          AND (@SystemUserId IS NULL OR se.SystemUserID = @SystemUserId)
          AND (@EnquiryReason IS NULL OR se.EnquiryReason LIKE '%' + @EnquiryReason + '%')
          AND (@SearchInput IS NULL OR se.SearchInput LIKE '%' + @SearchInput + '%')
          AND (@SearchIdentity IS NULL OR se.SearchIdentity LIKE '%' + @SearchIdentity + '%')
          AND (@EnquiryStatus IS NULL 
               OR (@EnquiryStatus = 'Complete' AND se.EnquiryStatusInd != 'P')
               OR (@EnquiryStatus = 'Pending' AND se.EnquiryStatusInd = 'P'))
          AND se.EnquiryReason <> 'TEST'
          AND se.EnquiryStatusInd <> 'D'
          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0);

        SELECT
            CAST(se.SubscriberID AS VARCHAR(20)) AS SubscriberID,
            CAST(se.SubscriberEnquiryID AS VARCHAR(20)) AS EnquiryID,
            ISNULL(se.SubscriberName, '') AS SubscriberName,
            ISNULL(sc.CatDescription, '') AS SubCategory,
            ISNULL(s.SubCategoryCode, '') AS SubCategoryCode,
            ISNULL(se.SystemUserID, '') AS SystemUserID,
            ISNULL(se.SystemUser, '') AS SystemUser,
            ISNULL(se.EnquiryReason, '') AS EnquiryReason,
            se.SubscriberEnquiryDate,
            ISNULL(p.ProductDesc, '') AS ProductDesc,
            ISNULL(se.SearchIdentity, '') AS SearchIdentity,
            ISNULL(se.SearchInput, '') AS SearchInput,
            CASE WHEN se.ProductID IN (43,44,45) THEN 'Consumer'
                 WHEN se.ProductID IN (46,47) THEN 'Commercial'
                 WHEN se.ProductID = 49 THEN 'Mobile'
                 ELSE 'None' END AS ProductCategory,
            ISNULL(se.EnquirySource, '') AS EnquirySource,
            CASE WHEN se.EnquiryStatusInd = 'P' THEN 'Pending' ELSE 'Complete' END AS EnquiryStatus
        FROM SubscriberEnquiry se WITH (NOLOCK)
        INNER JOIN Subscriber s WITH (NOLOCK) ON se.SubscriberID = s.SubscriberID
        INNER JOIN Product p ON se.ProductID = p.ProductID
        LEFT JOIN SubCategory sc ON s.SubCategoryCode = sc.SubCategoryCode
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND (@SubscriberName IS NULL OR se.SubscriberName LIKE '%' + @SubscriberName + '%')
          AND (@SubscriberId IS NULL OR se.SubscriberID = @SubscriberId)
          AND (@ProductId IS NULL OR se.ProductID = @ProductId)
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
          AND (@SubCategoryCode IS NULL OR LTRIM(RTRIM(s.SubCategoryCode)) = @SubCategoryCode)
          AND (@SystemUser IS NULL OR se.SystemUser LIKE '%' + @SystemUser + '%')
          AND (@SystemUserId IS NULL OR se.SystemUserID = @SystemUserId)
          AND (@EnquiryReason IS NULL OR se.EnquiryReason LIKE '%' + @EnquiryReason + '%')
          AND (@SearchInput IS NULL OR se.SearchInput LIKE '%' + @SearchInput + '%')
          AND (@SearchIdentity IS NULL OR se.SearchIdentity LIKE '%' + @SearchIdentity + '%')
          AND (@EnquiryStatus IS NULL 
               OR (@EnquiryStatus = 'Complete' AND se.EnquiryStatusInd != 'P')
               OR (@EnquiryStatus = 'Pending' AND se.EnquiryStatusInd = 'P'))
          AND se.EnquiryReason <> 'TEST'
          AND se.EnquiryStatusInd <> 'D'
          AND (@SourceFilter = ',' OR CHARINDEX(',' + LTRIM(RTRIM(se.EnquirySource)) + ',', @SourceFilter) > 0)
        ORDER BY se.SubscriberEnquiryDate DESC
        OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT @TotalRecords AS TotalRecords;
    """;

            using var conn = _context.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(sql, param);

            var data = (await multi.ReadAsync<EnquiryDetailItem>()).ToList();
            var total = await multi.ReadSingleAsync<int>();

            return new EnquiryDetailResponse
            {
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                Data = data,
                Pagination = new PaginationDto
                {
                    Page = r.Page,
                    PageSize = r.PageSize,
                    TotalRecords = total
                }
            };
        }

        //Billing Report

        // 1. Retrieve all billing configuration
        public async Task<List<BillingConfigItem>> GetAllBillingConfigsAsync()
{
    var sql = """
        SELECT 
            s.SubscriberID,
            ISNULL(s.SubscriberName, 'Unknown') AS SubscriberName,
            ISNULL(bp.BillingModel, 'NotConfigured') AS BillingModel,
            ISNULL(EnquirySource, 'N/A') AS EnquirySource,
            ISNULL(bp.ProductDesc, 'General') AS ProductDesc,
            bp.MonthlyFee,
            bp.AnnualFee,
            bp.IncludedEnquiries,
            bp.PricePerEnquiry,
            bp.PricePerReport,
            bp.UpdatedBy,
            bp.UpdatedDate
        FROM Subscriber s
        LEFT JOIN SubscriberBillingProfile bp ON s.SubscriberID = bp.SubscriberID
        ORDER BY s.SubscriberName;
    """;

    using var conn = _context.CreateConnection();
    return (await conn.QueryAsync<BillingConfigItem>(sql)).ToList();
}

        // 2. Update/create a client configuration
        //        public async Task UpdateBillingConfigAsync(UpdateBillingConfigRequest request)
        //{
        //    if (!new[] { "Subscription", "PerEnquiry", "Bundle", "AnnualSubscription" }.Contains(request.BillingModel))
        //        throw new ArgumentException("Invalid billing template.");

        //    var sql = """
        //        MERGE SubscriberBillingProfile AS target
        //        USING (SELECT @SubscriberID) AS source (SubscriberID)
        //        ON target.SubscriberID = source.SubscriberID
        //        WHEN MATCHED THEN
        //            UPDATE SET 
        //                BillingModel = @BillingModel,
        //                EnquirySource = @EnquirySource,
        //                ProductDesc = @ProductDesc, -- added for clarity
        //                MonthlyFee = @MonthlyFee,
        //                AnnualFee = @AnnualFee,
        //                IncludedEnquiries = @IncludedEnquiries,
        //                PricePerEnquiry = @PricePerEnquiry,
        //                PricePerReport = @PricePerReport,
        //                UpdatedBy = @UpdatedBy,
        //                UpdatedDate = GETDATE()
        //        WHEN NOT MATCHED THEN
        //            INSERT (SubscriberID, BillingModel, ProductDesc, MonthlyFee, AnnualFee, IncludedEnquiries, PricePerEnquiry, PricePerReport, UpdatedBy)
        //            VALUES (@SubscriberID, @BillingModel, @ProductDesc, @MonthlyFee, @AnnualFee, @IncludedEnquiries, @PricePerEnquiry, @PricePerReport, @UpdatedBy);
        //    """;

        //    using var conn = _context.CreateConnection();
        //    await conn.ExecuteAsync(sql, new
        //    {
        //        request.SubscriberID,
        //        request.BillingModel,
        //        request.ProductDesc,
        //        request.EnquirySource,
        //        request.MonthlyFee,
        //        request.AnnualFee,
        //        request.IncludedEnquiries,
        //        request.PricePerEnquiry,
        //        request.PricePerReport,
        //        request.UpdatedBy
        //    });
        //}     

        public async Task UpdateBillingConfigAsync(UpdateBillingConfigRequest request)
        {
            if (!new[] { "Subscription", "PerEnquiry", "Bundle", "AnnualSubscription" }.Contains(request.BillingModel))
                throw new ArgumentException("Invalid billing template.");

            var sql = """
    MERGE SubscriberBillingProfile AS target
    USING (SELECT @SubscriberID, @ProductDesc, @EnquirySource) AS source (SubscriberID, ProductDesc, EnquirySource)
    ON target.SubscriberID = source.SubscriberID
       AND (target.ProductDesc = source.ProductDesc OR (target.ProductDesc IS NULL AND source.ProductDesc IS NULL))
       AND (target.EnquirySource = source.EnquirySource OR (target.EnquirySource IS NULL AND source.EnquirySource IS NULL))
    WHEN MATCHED THEN
        UPDATE SET
            BillingModel = @BillingModel,
            EnquirySource = @EnquirySource,
            ProductDesc = @ProductDesc,
            MonthlyFee = @MonthlyFee,
            AnnualFee = @AnnualFee,
            IncludedEnquiries = @IncludedEnquiries,
            PricePerEnquiry = @PricePerEnquiry,
            PricePerReport = @PricePerReport,
            UpdatedBy = @UpdatedBy,
            UpdatedDate = GETDATE()
    WHEN NOT MATCHED THEN
        INSERT (SubscriberID, BillingModel, EnquirySource, ProductDesc, MonthlyFee, AnnualFee, IncludedEnquiries, PricePerEnquiry, PricePerReport, UpdatedBy)
        VALUES (@SubscriberID, @BillingModel, @EnquirySource, @ProductDesc, @MonthlyFee, @AnnualFee, @IncludedEnquiries, @PricePerEnquiry, @PricePerReport, @UpdatedBy);
    """;
            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(sql, new
            {
                request.SubscriberID,
                request.BillingModel,
                request.EnquirySource,
                request.ProductDesc,
                request.MonthlyFee,
                request.AnnualFee,
                request.IncludedEnquiries,
                request.PricePerEnquiry,
                request.PricePerReport,
                request.UpdatedBy
            });
        }

        public async Task<List<BillingSummaryItem>> GetBillingSummaryAsync(DateTime startDate, DateTime endDate,
            string? productDesc=null)
        {
            var endDatePlusOne = endDate.AddDays(1);

            // 1. Nombre d’enquêtes par client – même logique que GetUsageReportAsync
            var countSql = """
        SELECT 
            s.SubscriberID,
            COUNT(*) AS SearchCount
        FROM SubscriberEnquiry se
        INNER JOIN Subscriber s ON se.SubscriberID = s.SubscriberID
        INNER JOIN Product p ON se.ProductID = p.ProductID
        WHERE se.SubscriberEnquiryDate >= @StartDate
          AND se.SubscriberEnquiryDate < @EndDatePlusOne
          AND se.EnquiryStatusInd != 'D'
          AND ISNULL(se.EnquiryReason, '') <> 'TEST'
          AND (@ProductDesc IS NULL OR p.ProductDesc LIKE '%' + @ProductDesc + '%')
        GROUP BY s.SubscriberID;
    """;

            using var conn = _context.CreateConnection();

            var counts = await conn.QueryAsync(countSql, new { StartDate = startDate, EndDatePlusOne = endDatePlusOne, ProductDesc = productDesc?.Trim() });
            var countDict = counts.ToDictionary(x => (int)x.SubscriberID, x => (int)x.SearchCount);

            // 2. Config facturation – ON UTILISE BillingConfigItem
            //Dans GetBillingSummaryAsync, remplace configSql par:
            // 2. Config facturation – CORRIGÉ
            var configSql = """
    WITH RankedConfigs AS (
        SELECT
            bp.*,
            ROW_NUMBER() OVER (PARTITION BY bp.SubscriberID ORDER BY
                CASE WHEN bp.ProductDesc IS NOT NULL AND @ProductDesc IS NOT NULL THEN 1 ELSE 2 END
            ) AS Priority
        FROM SubscriberBillingProfile bp
        WHERE (bp.ProductDesc IS NULL)
           OR (@ProductDesc IS NULL)
           OR (bp.ProductDesc LIKE '%' + @ProductDesc + '%')
    )
    SELECT
        s.SubscriberID,
        s.SubscriberName,
        rc.BillingModel,
        rc.EnquirySource,
        rc.ProductDesc,
        ISNULL(rc.MonthlyFee, 0) AS MonthlyFee,
        ISNULL(rc.AnnualFee, 0) AS AnnualFee,
        ISNULL(rc.IncludedEnquiries, 0) AS IncludedEnquiries,
        ISNULL(rc.PricePerEnquiry, 0) AS PricePerEnquiry,
        ISNULL(rc.PricePerReport, 0) AS PricePerReport
    FROM Subscriber s
    INNER JOIN RankedConfigs rc ON s.SubscriberID = rc.SubscriberID AND rc.Priority = 1;
    """;

            // ← AJOUT DES PARAMÈTRES ICI
            var clients = await conn.QueryAsync<BillingConfigItem>(configSql, new
            {
                ProductDesc = productDesc?.Trim()
            });

            //        var configSql = """
            //    SELECT 
            //        s.SubscriberID,
            //        s.SubscriberName,
            //        bp.BillingModel,
            //        bp.ProductDesc,
            //        ISNULL(bp.MonthlyFee, 0) AS MonthlyFee,
            //        ISNULL(bp.AnnualFee, 0) AS AnnualFee,
            //        ISNULL(bp.IncludedEnquiries, 0) AS IncludedEnquiries,
            //        ISNULL(bp.PricePerEnquiry, 0) AS PricePerEnquiry,
            //        ISNULL(bp.PricePerReport, 0) AS PricePerReport
            //    FROM Subscriber s
            //    INNER JOIN SubscriberBillingProfile bp ON s.SubscriberID = bp.SubscriberID;
            //""";

            //var clients = await conn.QueryAsync<BillingConfigItem>(configSql);

            var result = new List<BillingSummaryItem>();

            foreach (var c in clients)
            {
                int enquiries = countDict.GetValueOrDefault(c.SubscriberID, 0);

                // DANS GetBillingSummaryAsync – UTILISE .GetValueOrDefault() AU LIEU DE ??
                decimal amount = c.BillingModel switch
                {
                    "Subscription" => c.MonthlyFee.GetValueOrDefault(),
                    "PerEnquiry" => enquiries * c.PricePerEnquiry.GetValueOrDefault(),
                    "Bundle" => c.MonthlyFee.GetValueOrDefault() +
                                            Math.Max(0, enquiries - c.IncludedEnquiries.GetValueOrDefault()) *
                                            c.PricePerEnquiry.GetValueOrDefault(),
                    "AnnualSubscription" => (c.AnnualFee.GetValueOrDefault() / 12m) +
                                            enquiries * c.PricePerReport.GetValueOrDefault(),
                    _ => 0m
                };

                result.Add(new BillingSummaryItem
                {
                    SubscriberID = c.SubscriberID,
                    SubscriberName = c.SubscriberName,
                    BillingModel = c.BillingModel,
                    EnquirySource = c.EnquirySource,
                    ProductDesc = c.ProductDesc,
                    EnquiriesThisPeriod = enquiries,
                    AmountToBillGHS = Math.Round(amount, 2),
                    BillingDetails = GetBillingDetails(c, enquiries)
                });
            }

            return result.OrderByDescending(x => x.AmountToBillGHS).ToList();
        }

        // 2. Helper – maintenant avec BillingConfigItem (plus de dynamic !)
        // GetBillingDetails – même chose avec GetValueOrDefault()
        private string GetBillingDetails(BillingConfigItem c, int enquiries)
        {
            return c.BillingModel switch
            {
                "Subscription" => $"Monthly fees : {c.MonthlyFee.GetValueOrDefault():0.00} GHS",
                "PerEnquiry" => $"{enquiries:N0} × {c.PricePerEnquiry.GetValueOrDefault():0.00} GHS",
                "Bundle" => $"Bundle {c.MonthlyFee.GetValueOrDefault():0.00} GHS " +
                                       $"({c.IncludedEnquiries.GetValueOrDefault()} included) + " +
                                       $"{Math.Max(0, enquiries - c.IncludedEnquiries.GetValueOrDefault()):N0} × " +
                                       $"{c.PricePerEnquiry.GetValueOrDefault():0.00} GHS",
                "AnnualSubscription" => $"Monthly-based {(c.AnnualFee.GetValueOrDefault() / 12m):0.00} GHS + " +
                                       $"{enquiries:N0} × {c.PricePerReport.GetValueOrDefault():0.00} GHS",
                _ => "Not configured"
            };
        }

        public Task<EnquiryReportResponse> GetSubscriberEnquiryReportAsync(DateTime startDate, DateTime endDate, string subscriberName, string sourceFilter, bool isDetailed, int page, int pageSize)
        {
            throw new NotImplementedException();
        }
    }
}