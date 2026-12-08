/// <summary>
/// 보스/몬스터 시그니처 쿨타임 진행도.
/// 0 = 사용 직후·시전 중, 1 = 사용 가능.
/// </summary>
public interface IMonsterSignatureCooldown
{
    float CooldownFill01 { get; }
}
