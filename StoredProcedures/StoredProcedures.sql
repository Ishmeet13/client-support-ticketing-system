-- ═══════════════════════════════════════════════════════════════════════════
-- SUPPORT TICKET SYSTEM — SQL Server Stored Procedures
-- Run against the SupportTicketDB database after EF migration
-- ═══════════════════════════════════════════════════════════════════════════

USE SupportTicketDB;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 1. sp_GetTicketsByStatus — Returns ticket counts grouped by status
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetTicketsByStatus
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Status,
        COUNT(*) AS TicketCount,
        ROUND(COUNT(*) * 100.0 / NULLIF((SELECT COUNT(*) FROM Tickets), 0), 1) AS Percentage
    FROM Tickets
    GROUP BY Status
    ORDER BY Status;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 2. sp_GetTicketsByPriority — Returns ticket counts grouped by priority
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetTicketsByPriority
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Priority,
        COUNT(*) AS TicketCount,
        SUM(CASE WHEN Status < 3 THEN 1 ELSE 0 END) AS ActiveCount
    FROM Tickets
    GROUP BY Priority
    ORDER BY Priority DESC;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 3. sp_GetAgentPerformance — Agent workload and resolution metrics
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetAgentPerformance
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.FullName AS AgentName,
        u.Email AS AgentEmail,
        COUNT(t.TicketId) AS TotalAssigned,
        SUM(CASE WHEN t.Status >= 3 THEN 1 ELSE 0 END) AS TotalResolved,
        SUM(CASE WHEN t.Status < 3 THEN 1 ELSE 0 END) AS ActiveTickets,
        ROUND(
            AVG(CASE
                WHEN t.ResolvedAt IS NOT NULL
                THEN DATEDIFF(MINUTE, t.CreatedAt, t.ResolvedAt) / 60.0
                ELSE NULL
            END), 1
        ) AS AvgResolutionHours,
        ROUND(
            CASE WHEN COUNT(t.TicketId) > 0
            THEN SUM(CASE WHEN t.Status >= 3 THEN 1 ELSE 0 END) * 100.0 / COUNT(t.TicketId)
            ELSE 0 END, 1
        ) AS ResolutionRate
    FROM AspNetUsers u
    INNER JOIN AspNetUserRoles ur ON u.Id = ur.UserId
    INNER JOIN AspNetRoles r ON ur.RoleId = r.Id AND r.Name = 'SupportAgent'
    LEFT JOIN Tickets t ON t.AssignedToId = u.Id
    GROUP BY u.Id, u.FullName, u.Email
    ORDER BY TotalResolved DESC;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 4. sp_GetTicketHistory — Full audit trail for a specific ticket
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetTicketHistory
    @TicketId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.HistoryId,
        h.Action,
        h.OldValue,
        h.NewValue,
        h.Notes,
        h.Timestamp,
        u.FullName AS ChangedByName
    FROM TicketHistories h
    INNER JOIN AspNetUsers u ON h.ChangedById = u.Id
    WHERE h.TicketId = @TicketId
    ORDER BY h.Timestamp DESC;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 5. sp_GetDashboardStats — Aggregate dashboard statistics
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetDashboardStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COUNT(*) AS TotalTickets,
        SUM(CASE WHEN Status = 0 THEN 1 ELSE 0 END) AS OpenTickets,
        SUM(CASE WHEN Status = 1 THEN 1 ELSE 0 END) AS InProgressTickets,
        SUM(CASE WHEN Status = 2 THEN 1 ELSE 0 END) AS AwaitingClientTickets,
        SUM(CASE WHEN Status = 3 THEN 1 ELSE 0 END) AS ResolvedTickets,
        SUM(CASE WHEN Status = 4 THEN 1 ELSE 0 END) AS ClosedTickets,
        SUM(CASE WHEN Priority = 3 AND Status < 3 THEN 1 ELSE 0 END) AS CriticalOpenTickets,
        SUM(CASE WHEN AssignedToId IS NULL AND Status = 0 THEN 1 ELSE 0 END) AS UnassignedTickets,
        ROUND(AVG(
            CASE WHEN ResolvedAt IS NOT NULL
            THEN DATEDIFF(MINUTE, CreatedAt, ResolvedAt) / 60.0
            ELSE NULL END
        ), 1) AS AvgResolutionHours,
        -- Tickets created today
        SUM(CASE WHEN CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE) THEN 1 ELSE 0 END) AS TodayCount,
        -- Tickets created this week
        SUM(CASE WHEN CreatedAt >= DATEADD(DAY, -7, GETUTCDATE()) THEN 1 ELSE 0 END) AS WeekCount
    FROM Tickets;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 6. sp_GetTicketTrend — Daily ticket creation counts for date range
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetTicketTrend
    @DaysBack INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH DateRange AS (
        SELECT CAST(DATEADD(DAY, -@DaysBack + 1, GETUTCDATE()) AS DATE) AS DateVal
        UNION ALL
        SELECT DATEADD(DAY, 1, DateVal)
        FROM DateRange
        WHERE DateVal < CAST(GETUTCDATE() AS DATE)
    )
    SELECT
        dr.DateVal AS [Date],
        FORMAT(dr.DateVal, 'MMM dd') AS Label,
        ISNULL(COUNT(t.TicketId), 0) AS TicketCount
    FROM DateRange dr
    LEFT JOIN Tickets t ON CAST(t.CreatedAt AS DATE) = dr.DateVal
    GROUP BY dr.DateVal
    ORDER BY dr.DateVal
    OPTION (MAXRECURSION 365);
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 7. sp_SearchTickets — Full-text search across tickets
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_SearchTickets
    @SearchTerm NVARCHAR(200),
    @StatusFilter INT = NULL,
    @PriorityFilter INT = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 15
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        t.TicketId,
        t.TicketNumber,
        t.Title,
        t.Status,
        t.Priority,
        t.Category,
        t.CreatedAt,
        t.UpdatedAt,
        creator.FullName AS CreatedByName,
        agent.FullName AS AssignedToName,
        TotalCount = COUNT(*) OVER()
    FROM Tickets t
    INNER JOIN AspNetUsers creator ON t.CreatedById = creator.Id
    LEFT JOIN AspNetUsers agent ON t.AssignedToId = agent.Id
    WHERE
        (@SearchTerm IS NULL OR @SearchTerm = '' OR
         t.Title LIKE '%' + @SearchTerm + '%' OR
         t.TicketNumber LIKE '%' + @SearchTerm + '%' OR
         t.Description LIKE '%' + @SearchTerm + '%')
        AND (@StatusFilter IS NULL OR t.Status = @StatusFilter)
        AND (@PriorityFilter IS NULL OR t.Priority = @PriorityFilter)
    ORDER BY t.CreatedAt DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO

-- ─────────────────────────────────────────────────────────────────────────
-- 8. sp_UpdateTicketStatus — Status change with history logging
-- ─────────────────────────────────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_UpdateTicketStatus
    @TicketId INT,
    @NewStatus INT,
    @ChangedById NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @OldStatus INT;
    SELECT @OldStatus = Status FROM Tickets WHERE TicketId = @TicketId;

    IF @OldStatus IS NULL
    BEGIN
        ROLLBACK; RAISERROR('Ticket not found.', 16, 1); RETURN;
    END

    -- Update ticket
    UPDATE Tickets SET
        Status = @NewStatus,
        UpdatedAt = GETUTCDATE(),
        ResolvedAt = CASE WHEN @NewStatus = 3 AND ResolvedAt IS NULL THEN GETUTCDATE() ELSE ResolvedAt END,
        ClosedAt = CASE WHEN @NewStatus = 4 THEN GETUTCDATE() ELSE ClosedAt END
    WHERE TicketId = @TicketId;

    -- Log history
    INSERT INTO TicketHistories (TicketId, Action, OldValue, NewValue, ChangedById, Timestamp)
    VALUES (@TicketId, 'Status Changed',
            CASE @OldStatus WHEN 0 THEN 'Open' WHEN 1 THEN 'InProgress' WHEN 2 THEN 'AwaitingClient'
                            WHEN 3 THEN 'Resolved' WHEN 4 THEN 'Closed' END,
            CASE @NewStatus WHEN 0 THEN 'Open' WHEN 1 THEN 'InProgress' WHEN 2 THEN 'AwaitingClient'
                            WHEN 3 THEN 'Resolved' WHEN 4 THEN 'Closed' END,
            @ChangedById, GETUTCDATE());

    COMMIT;
    SELECT @@ROWCOUNT AS RowsAffected;
END;
GO

PRINT '✅ All stored procedures created successfully.';
GO
