using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class TopicRepository : RepositoryBase<Topic>, ITopicRepository
{
    public TopicRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

