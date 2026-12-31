using C300.Models;
using C300.Repos;
using C300.Submissions;
using C300.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace C300.Services;

public class SlaBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SlaBackgroundService> _logger;

    public SlaBackgroundService(IServiceScopeFactory scopeFactory, ILogger<SlaBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        try
        {
            _logger.LogInformation("SLA background loop started.");
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var tickets = scope.ServiceProvider.GetRequiredService<TicketRepository>();
                    var notifications = scope.ServiceProvider.GetRequiredService<NotificationRepository>();
                    var users = scope.ServiceProvider.GetRequiredService<UserRepository>();
                    var email = scope.ServiceProvider.GetRequiredService<EmailService>();
                    var now = DateTime.UtcNow;
                    var active = await tickets.GetActiveSlaTicketsAsync(stoppingToken);
                    _logger.LogDebug("SLA background tick: {Count} active tickets.", active.Count);

                    foreach (var ticket in active)
                    {
                        _logger.LogDebug("Refreshing SLA ticket {TicketId}.", ticket.TicketId);
                        var result = await tickets.RefreshTicketSlaAsync(ticket.TicketId, now, stoppingToken);
                        _logger.LogDebug(
                            "SLA refresh {TicketId}: {State}, notify={Notify}.",
                            ticket.TicketId,
                            result?.State.ToString() ?? "null",
                            result?.Notify ?? false);
                        if (result is null || !result.Notify) continue;

                        var recipients = new[]
                        {
                            result.AssignedHelpdeskId,
                            result.RequesterId
                        }.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();

                        foreach (var recipientId in recipients)
                        {
                            var notification = new Notification
                            {
                                Type = NotificationType.TicketUpdate,
                                Title = $"SLA breached on ticket #{result.TicketId}",
                                Body = $"Ticket #{result.TicketId} ({result.Title}) has passed its response/resolution target without the required resolution.",
                                RelatedTicketId = result.TicketId,
                                PinPriority = 5,
                                IsActive = true,
                                CreatedById = "21019209" // seeded admin; notification.createdbyid has an FK to ITuser
                            };

                            await notifications.CreateForUserAsync(notification, recipientId, stoppingToken);

                            var user = await users.GetByUserIdAsync(recipientId, stoppingToken);
                            if (user is null) continue;

                            try
                            {
                                await email.SendAsync(
                                    user.Email,
                                    $"[IT Helpdesk] SLA breached on ticket #{result.TicketId}",
                                    $"<p>Ticket <strong>#{result.TicketId} — {System.Net.WebUtility.HtmlEncode(result.Title)}</strong> has passed its SLA target.</p>" +
                                    "<p>Please review and update the ticket as soon as possible.</p>",
                                    $"Ticket #{result.TicketId} — {result.Title} has passed its SLA target.",
                                    stoppingToken);
                            }
                            catch
                            {
                                // Email is best-effort; the in-app notification remains the source of truth.
                            }
                        }
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SLA background refresh failed.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SLA background loop stopped.");
        }
    }
}