var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.TicketingSample>("ticketingsample");

builder.Build().Run();
