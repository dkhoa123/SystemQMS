using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using SystemQMS.Extensions;

namespace SystemQMS.Hubs
{
    public class QmsHub : Hub
    {
        private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> GroupConnections = new();
        private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> ConnectionGroups = new();

        public static string GetUnitGroupName(int unitId) => $"Unit_{unitId}";
        public static string GetCounterGroupName(int counterId) => $"Counter_{counterId}";

        public override async Task OnConnectedAsync()
        {
            if (Context.User?.TryGetUnitId(out var tokenUnitId) == true)
            {
                await AddConnectionToGroupAsync(Context.ConnectionId, GetUnitGroupName(tokenUnitId));
            }

            var httpContext = Context.GetHttpContext();
            if (httpContext != null)
            {
                if (int.TryParse(httpContext.Request.Query["unitId"], out var queryUnitId) && queryUnitId > 0)
                {
                    await AddConnectionToGroupAsync(Context.ConnectionId, GetUnitGroupName(queryUnitId));
                }

                if (int.TryParse(httpContext.Request.Query["counterId"], out var queryCounterId) && queryCounterId > 0)
                {
                    await AddConnectionToGroupAsync(Context.ConnectionId, GetCounterGroupName(queryCounterId));
                }
            }

            await base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            if (ConnectionGroups.TryRemove(Context.ConnectionId, out var groups))
            {
                foreach (var groupName in groups.Keys)
                {
                    if (GroupConnections.TryGetValue(groupName, out var connections))
                    {
                        connections.TryRemove(Context.ConnectionId, out _);
                    }
                }
            }

            return base.OnDisconnectedAsync(exception);
        }

        public async Task JoinUnitGroup(int unitId, int? counterId = null)
        {
            if (unitId > 0)
            {
                await AddConnectionToGroupAsync(Context.ConnectionId, GetUnitGroupName(unitId));
            }

            if (counterId.HasValue && counterId.Value > 0)
            {
                await AddConnectionToGroupAsync(Context.ConnectionId, GetCounterGroupName(counterId.Value));
            }
        }

        public async Task LeaveUnitGroup(int unitId)
        {
            if (unitId <= 0) return;
            await RemoveConnectionFromGroupAsync(Context.ConnectionId, GetUnitGroupName(unitId));
        }

        public async Task JoinCounterGroup(int counterId)
        {
            if (counterId <= 0) return;
            await AddConnectionToGroupAsync(Context.ConnectionId, GetCounterGroupName(counterId));
        }

        public async Task LeaveCounterGroup(int counterId)
        {
            if (counterId <= 0) return;
            await RemoveConnectionFromGroupAsync(Context.ConnectionId, GetCounterGroupName(counterId));
        }

        public static async Task SendToUnitAndCounterAsync(
            IHubContext<QmsHub> hubContext,
            int unitId,
            int counterId,
            string method,
            object? payload,
            CancellationToken cancellationToken = default)
        {
            var unitGroup = GetUnitGroupName(unitId);
            await hubContext.Clients.Group(unitGroup).SendAsync(method, payload, cancellationToken);

            if (counterId <= 0) return;

            var counterGroup = GetCounterGroupName(counterId);
            var excludedConnections = GetGroupConnectionIds(unitGroup);

            if (excludedConnections.Count == 0)
            {
                await hubContext.Clients.Group(counterGroup).SendAsync(method, payload, cancellationToken);
            }
            else
            {
                await hubContext.Clients.GroupExcept(counterGroup, excludedConnections)
                    .SendAsync(method, payload, cancellationToken);
            }
        }

        private async Task AddConnectionToGroupAsync(string connectionId, string groupName)
        {
            await Groups.AddToGroupAsync(connectionId, groupName);

            var groupMembers = GroupConnections.GetOrAdd(groupName, _ => new ConcurrentDictionary<string, byte>());
            groupMembers.TryAdd(connectionId, 0);

            var memberGroups = ConnectionGroups.GetOrAdd(connectionId, _ => new ConcurrentDictionary<string, byte>());
            memberGroups.TryAdd(groupName, 0);
        }

        private async Task RemoveConnectionFromGroupAsync(string connectionId, string groupName)
        {
            await Groups.RemoveFromGroupAsync(connectionId, groupName);

            if (GroupConnections.TryGetValue(groupName, out var groupMembers))
            {
                groupMembers.TryRemove(connectionId, out _);
            }

            if (ConnectionGroups.TryGetValue(connectionId, out var memberGroups))
            {
                memberGroups.TryRemove(groupName, out _);
            }
        }

        private static IReadOnlyList<string> GetGroupConnectionIds(string groupName)
        {
            if (GroupConnections.TryGetValue(groupName, out var connections) && !connections.IsEmpty)
            {
                return connections.Keys.ToList();
            }

            return Array.Empty<string>();
        }
    }
}