using FirstCoreMVCWebApplication.Caching.Services;
using FirstCoreMVCWebApplication.Data;
using FirstCoreMVCWebApplication.Models.BrainStationEmployeeModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FirstCoreMVCWebApplication.Caching.Repository
{
    public class DepartmentRepository
    {
        #region Fields

        private readonly ApplicationDbContext _context;
        private readonly CacheManager _cacheManager;
        private readonly int _cacheAbsoluteDurationMinutes;
        private readonly int _cacheSlidingDurationMinutes;
        private readonly IConfiguration _configuration;

        #endregion

        #region Ctor
        public DepartmentRepository(ApplicationDbContext context,
            IConfiguration configuration,
            CacheManager cacheManager)
        {
            _context = context;
            _configuration = configuration;
            _cacheManager = cacheManager;
            _cacheAbsoluteDurationMinutes = _configuration.GetValue<int?>("CacheSettings:CacheAbsoluteDurationMinutes") ?? 30;
            _cacheSlidingDurationMinutes = _configuration.GetValue<int?>("CacheSettings:CacheSlidingDurationMinutes") ?? 30;
        }
        #endregion


        #region Methods In Memory Cache
        public async Task<List<Department>> GetAllDepartmentsAsync()
        {
            var cacheKey = "BrainStationDepartments.Department";

            if (!_cacheManager.TryGetValue(cacheKey, out List<Department>? departments))
            {
                departments = await _context.Departments.ToListAsync();

                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetPriority(CacheItemPriority.High);

                _cacheManager.Set(cacheKey, departments, cacheEntryOptions);
            }

            return departments ?? new List<Department>();
        }

        public async Task<List<Department>> GetAddDepartmentById(int departmentId)
        {
            var cacheKey = $"BrainStationDepartments.Department.{departmentId}";

            if (!_cacheManager.TryGetValue(cacheKey, out List<Department>? department))
            {
                department = await _context.Departments.ToListAsync();

                /// Configure Sliding expiration
                var _CacheSlidingDurationMinutes = new MemoryCacheEntryOptions()
                    .SetPriority(CacheItemPriority.High)
                    .SetSlidingExpiration(TimeSpan.FromMinutes(30));

                /// Configure Absolute expiration
                var _CacheAbsoluteDurationMinutes = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(30))
                    .SetPriority(CacheItemPriority.Low);

                _cacheManager.Set(cacheKey, department, _CacheSlidingDurationMinutes);
            }

            return department ?? new List<Department>();
        }

        public async Task AddDepartment(Department department)
        {
            _context.Departments.Add(department);
            await _context.SaveChangesAsync();
            RemoveDepartmentFromCache();
        }

        public void RemoveDepartmentFromCache()
        {
            var cacheKey = "BrainStationDepartments.Department";
            _cacheManager.Remove(cacheKey);
        }

        #endregion
    }
}
