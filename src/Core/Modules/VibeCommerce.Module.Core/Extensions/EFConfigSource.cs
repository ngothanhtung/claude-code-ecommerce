using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Core.Extensions;

public class EFConfigSource(Action<DbContextOptionsBuilder> optionsAction) : IConfigurationSource
{
    private readonly Action<DbContextOptionsBuilder> _optionsAction = optionsAction;

    public IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        return new EFConfigProvider(_optionsAction);
    }
}
