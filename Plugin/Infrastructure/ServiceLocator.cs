using System;
using Microsoft.Extensions.DependencyInjection;

namespace AcadPlugin.Infrastructure
{
    public static class ServiceLocator
    {
        private static IServiceProvider? _provider;

        public static void Initialize(IServiceCollection services)
        {
            _provider = services.BuildServiceProvider();
        }

        public static T Get<T>() where T : notnull
        {
            if (_provider == null)
                throw new InvalidOperationException("ServiceLocator не инициализирован. Вызовите Program.Load().");

            return _provider.GetRequiredService<T>();
        }
    }
}
