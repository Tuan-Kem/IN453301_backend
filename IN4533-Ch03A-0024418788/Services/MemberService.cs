using EduHub.Api.Data;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Api.Services;

public class MemberService : IMemberService
{
    private readonly AppDbContext _db;
    public MemberService(AppDbContext db) => _db = db;

    // TODO(ch3a-T5): AsNoTracking, OrderBy FullName, Skip/Take, Select to MemberDto.
    public async Task<IReadOnlyList<MemberDto>> GetAllAsync(int page, int size)
        => await _db.Members
            .AsNoTracking()
            .OrderBy(m => m.FullName)
            .Skip((page - 1) * size).Take(size)
            .Select(m => new MemberDto(m.Id, m.FullName, m.Email))
            .ToListAsync();
    // TODO(ch3a-T5): Select to MemberDto; null when not found.
    public async Task<MemberDto?> GetAsync(int id)
        => await _db.Members
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new MemberDto(m.Id, m.FullName, m.Email))
            .FirstOrDefaultAsync();
    // TODO(ch3a-T5): Conflict when the e-mail is already used (compare the normalised e-mail from ToEntity);
    //   otherwise Add, SaveChangesAsync and return Ok(entity.ToDto()).
    public async Task<ServiceResult<MemberDto>> CreateAsync(CreateMemberRequest request)
    {
        var entity = request.ToEntity();
        if (await _db.Members.AnyAsync(m => m.Email == entity.Email))
            return ServiceResult<MemberDto>.Conflict($"Email '{entity.Email}' is already in use.");

        _db.Members.Add(entity);
        await _db.SaveChangesAsync();
        return ServiceResult<MemberDto>.Ok(entity.ToDto());
    }
}
