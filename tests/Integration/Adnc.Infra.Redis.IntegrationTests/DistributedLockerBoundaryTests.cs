using System.Diagnostics;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class DistributedLockerBoundaryTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    private readonly IDistributedLocker _locker = fixture.Locker;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sync_and_async_calls_share_the_same_lock(bool acquireAsync)
    {
        var key = NewKey();
        var owner = acquireAsync ? await _locker.LockAsync(key) : _locker.Lock(key);
        var second = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(owner.Success);
            Assert.False(acquireAsync ? _locker.Lock(key).Success : (await _locker.LockAsync(key)).Success);
            Assert.True(acquireAsync
                ? _locker.SafedUnLock(key, owner.LockValue)
                : await _locker.SafedUnLockAsync(key, owner.LockValue));
            second = acquireAsync ? _locker.Lock(key) : await _locker.LockAsync(key);
            Assert.True(second.Success);
            Assert.NotEqual(owner.LockValue, second.LockValue);
        }
        finally
        {
            if (second.Success)
            {
                await _locker.SafedUnLockAsync(key, second.LockValue);
            }
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Releasing_an_auto_renewed_lock_allows_another_auto_renewed_owner(bool releaseAsync)
    {
        var key = NewKey();
        var first = await _locker.LockAsync(key, 2, true);
        var second = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(first.Success);
            Assert.True(releaseAsync
                ? await _locker.SafedUnLockAsync(key, first.LockValue)
                : _locker.SafedUnLock(key, first.LockValue));
            second = await _locker.LockAsync(key, 2, true);
            Assert.True(second.Success);
            Assert.NotEqual(first.LockValue, second.LockValue);
            await Task.Delay(TimeSpan.FromSeconds(3));
            var contender = await _locker.LockAsync(key);
            try
            {
                Assert.False(contender.Success);
            }
            finally
            {
                if (contender.Success)
                {
                    await _locker.SafedUnLockAsync(key, contender.LockValue);
                }
            }
        }
        finally
        {
            if (second.Success)
            {
                await _locker.SafedUnLockAsync(key, second.LockValue);
            }
            if (first.Success)
            {
                await _locker.SafedUnLockAsync(key, first.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Releasing_a_nonexistent_lock_returns_false(bool useAsync)
    {
        var key = NewKey();
        var released = useAsync
            ? await _locker.SafedUnLockAsync(key, "not-an-owner")
            : _locker.SafedUnLock(key, "not-an-owner");
        Assert.False(released);
    }

    [Fact]
    public async Task Expired_owner_cannot_stop_a_new_owners_renewal()
    {
        var key = NewKey();
        var first = await _locker.LockAsync(key, 1);
        var second = (Success: false, LockValue: string.Empty);
        var contender = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(first.Success);
            var elapsed = Stopwatch.StartNew();
            while (!second.Success && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(50);
                second = await _locker.LockAsync(key, 2, true);
            }
            Assert.True(second.Success);
            Assert.False(await _locker.SafedUnLockAsync(key, first.LockValue));
            await Task.Delay(TimeSpan.FromSeconds(3));
            contender = await _locker.LockAsync(key);
            Assert.False(contender.Success);
        }
        finally
        {
            if (contender.Success)
            {
                await _locker.SafedUnLockAsync(key, contender.LockValue);
            }
            if (second.Success)
            {
                await _locker.SafedUnLockAsync(key, second.LockValue);
            }
            if (first.Success)
            {
                await _locker.SafedUnLockAsync(key, first.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Large_valid_timeout_does_not_overflow(bool useAsync)
    {
        var key = NewKey();
        var owner = (Success: false, LockValue: string.Empty);
        try
        {
            owner = useAsync ? await _locker.LockAsync(key, 2_147_484) : _locker.Lock(key, 2_147_484);
            Assert.True(owner.Success);
            Assert.False(string.IsNullOrEmpty(owner.LockValue));
        }
        finally
        {
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Maximum_timeout_can_be_auto_renewed(bool useAsync)
    {
        var key = NewKey();
        var owner = (Success: false, LockValue: string.Empty);
        try
        {
            owner = useAsync ? await _locker.LockAsync(key, int.MaxValue, true) : _locker.Lock(key, int.MaxValue, true);
            Assert.True(owner.Success);
        }
        finally
        {
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task New_owner_can_renew_after_previous_auto_renewed_lock_is_lost(bool acquireAsync)
    {
        var key = Guid.NewGuid().ToString("N");
        var first = await _locker.LockAsync(key, 2, true);
        var second = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(first.Success);
            Assert.True(await Database.KeyDeleteAsync($"adnc:locker:{key}"));
            second = acquireAsync ? await _locker.LockAsync(key, 2, true) : _locker.Lock(key, 2, true);
            Assert.True(second.Success);
            Assert.False(await _locker.SafedUnLockAsync(key, first.LockValue));
            await Task.Delay(TimeSpan.FromSeconds(3));
            var contender = await _locker.LockAsync(key);
            try
            {
                Assert.False(contender.Success);
            }
            finally
            {
                if (contender.Success)
                {
                    await _locker.SafedUnLockAsync(key, contender.LockValue);
                }
            }
        }
        finally
        {
            if (second.Success)
            {
                await _locker.SafedUnLockAsync(key, second.LockValue);
            }
            if (first.Success)
            {
                await _locker.SafedUnLockAsync(key, first.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Lock_rejects_missing_keys_for_both_call_styles(string? key)
    {
        Assert.ThrowsAny<ArgumentException>(() => _locker.Lock(key!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _locker.LockAsync(key!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Unlock_rejects_missing_tokens_for_both_call_styles(string? token)
    {
        var key = NewKey();
        Assert.ThrowsAny<ArgumentException>(() => _locker.SafedUnLock(key, token!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _locker.SafedUnLockAsync(key, token!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Unlock_rejects_missing_keys_for_both_call_styles(string? key)
    {
        Assert.ThrowsAny<ArgumentException>(() => _locker.SafedUnLock(key!, "token"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _locker.SafedUnLockAsync(key!, "token"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Lock_rejects_nonpositive_timeouts_for_both_call_styles(int timeout)
    {
        var key = NewKey();
        Assert.Throws<ArgumentOutOfRangeException>(() => _locker.Lock(key, timeout));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _locker.LockAsync(key, timeout));
    }
}
