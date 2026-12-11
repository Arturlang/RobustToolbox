using System;
using Robust.Shared.Log;
using Robust.Shared.Timing;

namespace Robust.Server
{
    /// <summary>
    ///     Top level class that controls the game logic of the server.
    /// </summary>
    [NotContentImplementable]
    public interface IBaseServer
    {
        /// <summary>
        ///     The maximum number of players allowed in the server.
        /// </summary>
        int MaxPlayers { get; }

        /// <summary>
        ///     The displayed name of our server.
        /// </summary>
        string ServerName { get; }

        /// <summary>
        ///     Sets up the server, loads the game, gets ready for client connections.
        /// </summary>
        /// <returns></returns>
        bool Start(ServerOptions options, Func<ILogHandler>? logHandler = null);

        /// <summary>
        ///     Hard restarts the server, shutting it down, kicking all players, and starting the server again.
        /// </summary>
        void Restart();

        /// <summary>
        ///     Shuts down the server, and ends the process.
        /// </summary>
        /// <param name="reason">Reason why the server was shut down.</param>
        void Shutdown(string? reason);

        /// <summary>
        ///     Enters the main loop of the server. This functions blocks until the server is shut down.
        /// </summary>
        void MainLoop();

        /// <summary>
        ///     Content's part of a slow tick line (<see cref="Robust.Shared.CVars.ServerSlowTickMs"/>), called on the
        ///     main thread only when a line is written.
        /// </summary>
        Func<string?>? SlowTickDetail { get; set; }

        /// <summary>
        ///     Each server tick, after its state send, on the main thread: the tick's times. For content's own tick
        ///     statistics and stall log. Called before the slow tick line, so content can prepare its detail.
        /// </summary>
        Action<ServerTickTimes>? TickTimes { get; set; }
    }

    /// <summary>The times of one server tick (ms) and the GCs since the tick before</summary>
    public readonly record struct ServerTickTimes(
        uint Tick,
        double SinceLastMs,
        double WorkMs,
        double InputMs,
        double EngineMs,
        double ContentMs,
        double StateMs,
        double FlushMs,
        double BehindMs,
        int Gc0,
        int Gc1,
        int Gc2,
        double GcPauseMs,
        bool Slow);

    internal interface IBaseServerInternal : IBaseServer
    {
        ServerOptions Options { get; }
        bool ContentStart { set; }

        void OverrideMainLoop(IGameLoop gameLoop);
        void SetCommandLineArgs(CommandLineArgs args);
    }
}
