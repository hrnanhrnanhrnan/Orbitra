using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Orbitra
using Orbitra.Abstractions.Dispatching;
using Orbitra.Abstractions.Requests;
using Orbitra.Abstractions.Pipelines;
using Orbitra.DependencyInjection.Microsoft.Generated;
using Orbitra.Core.Pipelines.Builders.Extensions;
using Orbitra.Core.Pipelines.Abstractions;

namespace A_Bench
{
    internal static partial class Log
    {
        [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Input: {Request}")]
        public static partial void Input(this ILogger logger, object? request);

        [LoggerMessage(EventId = 1002, Level = LogLevel.Debug, Message = "Start {RequestType} CorrelationId={CorrelationId}")]
        public static partial void InputStartCorrelation(this ILogger logger, string? requestType, string? correlationId);

        [LoggerMessage(EventId = 1003, Level = LogLevel.Debug, Message = "End {RequestType} CorrelationId={CorrelationId}")]
        public static partial void InputEndCorrelation(this ILogger logger, string? requestType, string? correlationId);

        [LoggerMessage(EventId = 1004, Level = LogLevel.Debug, Message = "Sampled request {RequestType}: {Request}")]
        public static partial void InputSampling(this ILogger logger, string? requestType, object? request);
    }

    // Orbitra types
    namespace F
    {
        public sealed record GetUserQuery(int Id) : IQuery<int>;

        internal sealed class GetUserQueryHandler : IQueryHandler<GetUserQuery, int>
        {
            public Task<int> HandleAsync(GetUserQuery q, CancellationToken token = default)
                => Task.FromResult(q.Id);
        }

        public sealed class ProbeBehaviour<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            private static long _hits;
            public long Hits => Interlocked.Read(ref _hits);

            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                Interlocked.Increment(ref _hits);
                return next();
            }
        }

        public sealed class LoggingPipelineBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                logger.Input(request);
                return next();
            }
        }

        public sealed class MetricsBehaviour<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            private static long _count, _ticksTotal, _errors;
            public long Count => Interlocked.Read(ref _count);
            public long Errors => Interlocked.Read(ref _errors);
            public double MeanLatencyUs
            {
                get
                {
                    var c = Interlocked.Read(ref _count);
                    if (c == 0)
                    {
                        return 0;
                    }

                    var ticks = Interlocked.Read(ref _ticksTotal);
                    return (double)ticks * 1_000_000 / Stopwatch.Frequency / c;
                }
            }
            public async Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                var start = Stopwatch.GetTimestamp();
                try
                {
                    return await next();
                }
                catch
                {
                    Interlocked.Increment(ref _errors);
                    throw;
                }
                finally
                {
                    var elapsed = Stopwatch.GetTimestamp() - start;
                    Interlocked.Increment(ref _count);
                    Interlocked.Add(ref _ticksTotal, elapsed);
                }
            }
        }

        public sealed class ValidationBehaviour<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                if (request is GetUserQuery q)
                {
                    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(q.Id, 0, nameof(q.Id));
                }

                return next();
            }
        }

        public sealed class CorrelationBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public async Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                string? correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");
                using Activity? activity = Activity.Current is null
                    ? new Activity("Orbitra.Request").Start()
                    : null;

                activity?.SetTag("correlation_id", correlationId);

                logger.InputStartCorrelation(typeof(TRequest).Name, correlationId);
                try
                {
                    return await next();
                }
                finally
                {
                    logger.InputEndCorrelation(typeof(TRequest).Name, correlationId);
                }
            }
        }

        public sealed class SamplingLoggerBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            private static int _counter;
            private const int SampleEvery = 1024;

            public async Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                int x = Interlocked.Increment(ref _counter);
                bool shouldLog = (x % SampleEvery) == 0;

                if (shouldLog)
                {
                    logger.InputSampling(typeof(TRequest).Name, request);
                }

                return await next();
            }
        }

        public sealed class NoopBehaviour1<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                return next();
            }
        }

        public sealed class NoopBehaviour2<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                return next();
            }
        }

        public sealed class NoopBehaviour3<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            public Task<TResult> HandleAsync(TRequest request, DispatchHandlerDelegate<TResult> next, CancellationToken token = default)
            {
                return next();
            }
        }

    }

    // MediatR types
    namespace M
    {
        using MediatR;

        public interface IQuery<T> : IRequest<T> { }
        public sealed record GetUserQuery(int Id) : IQuery<int>;

        internal sealed class GetUserQueryHandler : IRequestHandler<GetUserQuery, int>
        {
            public Task<int> Handle(GetUserQuery q, CancellationToken token) => Task.FromResult(q.Id);
        }

        public sealed class ProbeBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
            where TRequest : notnull
        {
            private static long _hits;
            public long Hits => Interlocked.Read(ref _hits);

            public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken token)
            {
                Interlocked.Increment(ref _hits);
                return await next();
            }
        }

        public sealed class LoggingPipelineBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehavior<TRequest, TResult>
                where TRequest : notnull
        {
            public Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken token)
            {
                logger.Input(request);
                return next();
            }
        }

        public sealed class MetricsBehaviour<TRequest, TResult> : IPipelineBehavior<TRequest, TResult>
            where TRequest : IRequest<TResult>
        {
            private static long _count, _ticksTotal, _errors;
            public long Count => Interlocked.Read(ref _count);
            public long Errors => Interlocked.Read(ref _errors);
            public double MeanLatencyUs
            {
                get
                {
                    var c = Interlocked.Read(ref _count);
                    if (c == 0)
                    {
                        return 0;
                    }

                    var ticks = Interlocked.Read(ref _ticksTotal);
                    return (double)ticks * 1_000_000 / Stopwatch.Frequency / c;
                }
            }
            public async Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken token)
            {
                var start = Stopwatch.GetTimestamp();
                try
                {
                    return await next();
                }
                catch
                {
                    Interlocked.Increment(ref _errors);
                    throw;
                }
                finally
                {
                    var elapsed = Stopwatch.GetTimestamp() - start;
                    Interlocked.Increment(ref _count);
                    Interlocked.Add(ref _ticksTotal, elapsed);
                }
            }
        }

        public sealed class ValidationBehaviour<TRequest, TResult> : IPipelineBehavior<TRequest, TResult>
            where TRequest : notnull
        {
            public Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken token)
            {
                if (request is GetUserQuery q)
                {
                    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(q.Id, 0, nameof(q.Id));
                }

                return next();
            }
        }

        public sealed class CorrelationBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehavior<TRequest, TResult>
            where TRequest : notnull
        {
            public async Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken token)
            {
                string? correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");
                using Activity? activity = Activity.Current is null
                    ? new Activity("MediatR.Request").Start()
                    : null;

                activity?.SetTag("correlation_id", correlationId);

                logger.InputStartCorrelation(typeof(TRequest).Name, correlationId);
                try
                {
                    return await next();
                }
                finally
                {
                    logger.InputEndCorrelation(typeof(TRequest).Name, correlationId);
                }
            }
        }

        public sealed class SamplingLoggerBehaviour<TRequest, TResult>(ILogger<GetUserQuery> logger)
            : IPipelineBehavior<TRequest, TResult>
            where TRequest : notnull
        {
            private static int _counter;
            private const int SampleEvery = 1024;

            public async Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken token)
            {
                int x = Interlocked.Increment(ref _counter);
                bool shouldLog = (x % SampleEvery) == 0;

                if (shouldLog)
                {
                    logger.InputSampling(nameof(TRequest), request);
                }

                return await next();
            }
        }

        public sealed class NoopBehavior1<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
            where TRequest : notnull
        {
            public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken token)
            {
                return next();
            }
        }

        public sealed class NoopBehavior2<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
            where TRequest : notnull
        {
            public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken token)
            {
                return next();
            }
        }

        public sealed class NoopBehavior3<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
            where TRequest : notnull
        {
            public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken token)
            {
                return next();
            }
        }

    }

    // BENCHMARKS
    [MemoryDiagnoser]
    [HideColumns("Job", "Error", "StdDev", "Median", "RatioSD", "Alloc Ratio")]
    [SimpleJob(RuntimeMoniker.Net90)]
    [DisassemblyDiagnoser]
    public class DispatcherA_B
    {
        public enum PipelineCount { Zero = 0, One = 1, Three = 3, Nine = 9 }

        [Params(PipelineCount.Zero, PipelineCount.One, PipelineCount.Three, PipelineCount.Nine)]
        public PipelineCount Pipelines { get; set; }

        [Params(false)]
        public bool ReuseRequest { get; set; }

        // Orbitra
        private IServiceProvider _fSp0 = default!;
        private IServiceProvider _fSp1 = default!;
        private IServiceProvider _fSp3 = default!;
        private IServiceProvider _fSp9 = default!;
        private IDispatcher _f0 = default!;
        private IDispatcher _f1 = default!;
        private IDispatcher _f3 = default!;
        private IDispatcher _f9 = default!;
        private readonly F.GetUserQuery _fReused = new(42);

        // MediatR
        private IServiceProvider _mSp0 = default!;
        private IServiceProvider _mSp1 = default!;
        private IServiceProvider _mSp3 = default!;
        private IServiceProvider _mSp9 = default!;
        private MediatR.IMediator _m0 = default!;
        private MediatR.IMediator _m1 = default!;
        private MediatR.IMediator _m3 = default!;
        private MediatR.IMediator _m9 = default!;
        private readonly M.GetUserQuery _mReused = new(42);

        [GlobalSetup]
        public void Setup()
        {
            // Orbitra: 0,1,3,9 pipelines
            (_fSp0, _f0) = BuildDispatcher(pipes: 0);
            WarmupDispatcher(_f0, _fReused);

            (_fSp1, _f1) = BuildDispatcher(pipes: 1);
            WarmupDispatcher(_f1, _fReused);

            (_fSp3, _f3) = BuildDispatcher(pipes: 3);
            WarmupDispatcher(_f3, _fReused);

            (_fSp9, _f9) = BuildDispatcher(pipes: 9);
            WarmupDispatcher(_f9, _fReused);

            // MediatR: 0,1,3,9 pipelines
            (_mSp0, _m0) = BuildMediatR(pipes: 0);
            WarmupMediatR(_m0, _mReused);

            (_mSp1, _m1) = BuildMediatR(pipes: 1);
            WarmupMediatR(_m1, _mReused);

            (_mSp3, _m3) = BuildMediatR(pipes: 3);
            WarmupMediatR(_m3, _mReused);

            (_mSp9, _m9) = BuildMediatR(pipes: 9);
            WarmupMediatR(_m9, _mReused);
        }

        // Benchmarks
        [Benchmark(Baseline = true, Description = "Orbitra")]
        public Task<int> Dispatch_Orbitra()
        {
            var disp = Pipelines switch
            {
                PipelineCount.Zero => _f0,
                PipelineCount.One => _f1,
                PipelineCount.Three => _f3,
                PipelineCount.Nine => _f9,
                _ => _f0
            };
            return ReuseRequest
                ? disp.DispatchAsync(_fReused)
                : disp.DispatchAsync(new F.GetUserQuery(42));
        }

        [Benchmark(Description = "MediatR")]
        public Task<int> Dispatch_MediatR()
        {
            var med = Pipelines switch
            {
                PipelineCount.Zero => _m0,
                PipelineCount.One => _m1,
                PipelineCount.Three => _m3,
                PipelineCount.Nine => _m9,
                _ => _m0
            };
            return ReuseRequest
                ? med.Send(_mReused)
                : med.Send(new M.GetUserQuery(42));
        }

        // Builders
        private static (IServiceProvider sp, IDispatcher d) BuildDispatcher(int pipes)
        {
            var services = new ServiceCollection();
            services.AddLogging(b => b.ClearProviders());

            var config = services
                .AddDispatcher()
                .AddHandlers();

            AddPipelines(pipes, config, useGating: true, sync: false);

            var sp = services.BuildServiceProvider();
            var d = sp.GetRequiredService<IDispatcher>();
            return (sp, d);
        }

        private static void AddPipelines(int pipes, IDispatcherConfigurator config, bool useGating, bool sync = true)
        {
            List<Type> firstPipeline = [typeof(F.ProbeBehaviour<,>)];
            List<Type> threePipelines = [typeof(F.LoggingPipelineBehaviour<,>), typeof(F.MetricsBehaviour<,>)];
            List<Type> ninePipelines = [
                typeof(F.ValidationBehaviour<,>),
                typeof(F.CorrelationBehaviour<,>),
                typeof(F.SamplingLoggerBehaviour<,>),
                typeof(F.NoopBehaviour1<,>),
                typeof(F.NoopBehaviour2<,>),
                typeof(F.NoopBehaviour3<,>)
            ];

            static IPipelineBehaviourStart AddGating(IPipelineBehaviourRules builder, bool sync)
                => sync
                    ? builder
                        .EnabledWhen(_ => true)
                        .IncludeQueries()
                        .When((_, _, _) => true)
                        .OtherwiseAll()
                    : builder
                        .EnabledWhen((_, _, _) => Task.FromResult(true))
                        .IncludeQueries()
                        .When((_, _, _) => Task.FromResult(true))
                        .OtherwiseAll();

            if (pipes >= 1)
            {
                foreach (var type in firstPipeline)
                {
                    var onePipe = config.AddPipelineBehaviour(type);
                    if (useGating)
                    {
                        AddGating(onePipe, sync);
                    }
                }
            }
            if (pipes >= 3)
            {
                foreach (var type in threePipelines)
                {
                    var threePipes = config.AddPipelineBehaviour(type);
                    if (useGating)
                    {
                        AddGating(threePipes, sync);
                    }
                }
            }

            if (pipes >= 9)
            {
                foreach (var type in ninePipelines)
                {
                    var ninePipes = config.AddPipelineBehaviour(type);
                    if (useGating)
                    {
                        AddGating(ninePipes, sync);
                    }
                }
            }
        }

        private static (IServiceProvider sp, MediatR.IMediator m) BuildMediatR(int pipes)
        {
            var services = new ServiceCollection();
            services.AddLogging(b => b.ClearProviders());

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(M.GetUserQueryHandler).Assembly));

            if (pipes >= 1)
            {
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.ProbeBehavior<M.GetUserQuery, int>>();
            }
            if (pipes >= 3)
            {
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.LoggingPipelineBehaviour<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.MetricsBehaviour<M.GetUserQuery, int>>();
            }
            if (pipes >= 9)
            {
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.ValidationBehaviour<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.CorrelationBehaviour<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.SamplingLoggerBehaviour<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.NoopBehavior1<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.NoopBehavior2<M.GetUserQuery, int>>();
                services.AddTransient<MediatR.IPipelineBehavior<M.GetUserQuery, int>, M.NoopBehavior3<M.GetUserQuery, int>>();
            }

            var sp = services.BuildServiceProvider();
            var m = sp.GetRequiredService<MediatR.IMediator>();
            return (sp, m);
        }

        private static void WarmupDispatcher(IDispatcher d, F.GetUserQuery reused)
        {
            for (int i = 0; i < 10_000; i++)
            {
                d.DispatchAsync(reused).GetAwaiter().GetResult();
            }
        }

        private static void WarmupMediatR(MediatR.IMediator m, M.GetUserQuery reused)
        {
            for (int i = 0; i < 10_000; i++)
            {
                m.Send(reused).GetAwaiter().GetResult();
            }
        }
    }
}
