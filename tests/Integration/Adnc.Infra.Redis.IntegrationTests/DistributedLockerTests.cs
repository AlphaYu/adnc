using System.Diagnostics;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class DistributedLockerTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    private readonly IDistributedLocker _locker = fixture.Locker;

    [Fact]
    public void Sync_lock_requires_the_owner_token_to_release()
    {
        var key = NewKey();
        var owner = _locker.Lock(key);
        try
        {
            Assert.True(owner.Success);
            Assert.False(string.IsNullOrWhiteSpace(owner.LockValue));
            var contender = _locker.Lock(key);
            Assert.False(contender.Success);
            Assert.Equal(string.Empty, contender.LockValue);
            Assert.False(_locker.SafedUnLock(key, "not-the-owner"));
            Assert.False(_locker.Lock(key).Success);
            Assert.True(_locker.SafedUnLock(key, owner.LockValue));
            Assert.False(_locker.SafedUnLock(key, owner.LockValue));

            var nextOwner = _locker.Lock(key);
            try
            {
                Assert.True(nextOwner.Success);
                Assert.NotEqual(owner.LockValue, nextOwner.LockValue);
            }
            finally
            {
                if (nextOwner.Success)
                {
                    _locker.SafedUnLock(key, nextOwner.LockValue);
                }
            }
        }
        finally
        {
            if (owner.Success)
            {
                _locker.SafedUnLock(key, owner.LockValue);
            }
        }
    }

    [Fact]
    public async Task Async_lock_requires_the_owner_token_to_release()
    {
        var key = NewKey();
        var owner = await _locker.LockAsync(key);
        try
        {
            Assert.True(owner.Success);
            Assert.False(string.IsNullOrWhiteSpace(owner.LockValue));
            var contender = await _locker.LockAsync(key);
            Assert.False(contender.Success);
            Assert.Equal(string.Empty, contender.LockValue);
            Assert.False(await _locker.SafedUnLockAsync(key, "not-the-owner"));
            Assert.False((await _locker.LockAsync(key)).Success);
            Assert.True(await _locker.SafedUnLockAsync(key, owner.LockValue));
            Assert.False(await _locker.SafedUnLockAsync(key, owner.LockValue));
            var nextOwner = await _locker.LockAsync(key);
            try
            {
                Assert.True(nextOwner.Success);
                Assert.NotEqual(owner.LockValue, nextOwner.LockValue);
            }
            finally
            {
                if (nextOwner.Success)
                {
                    await _locker.SafedUnLockAsync(key, nextOwner.LockValue);
                }
            }
        }
        finally
        {
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Fact]
    public async Task Concurrent_contenders_have_exactly_one_owner()
    {
        var key = NewKey();
        var attempts = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => _locker.LockAsync(key, 10)));
        try
        {
            var winner = Assert.Single(attempts, attempt => attempt.Success);
            Assert.False(string.IsNullOrWhiteSpace(winner.LockValue));
            Assert.All(attempts.Where(attempt => !attempt.Success), attempt => Assert.Equal(string.Empty, attempt.LockValue));
        }
        finally
        {
            foreach (var attempt in attempts.Where(attempt => attempt.Success))
            {
                await _locker.SafedUnLockAsync(key, attempt.LockValue);
            }
        }
    }

    [Fact]
    public async Task Expired_owner_cannot_unlock_a_new_owner()
    {
        var key = NewKey();
        var first = await _locker.LockAsync(key, 1);
        Assert.True(first.Success);
        var next = (Success: false, LockValue: string.Empty);
        try
        {
            var elapsed = Stopwatch.StartNew();
            while (!next.Success && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(50);
                next = await _locker.LockAsync(key, 5);
            }

            Assert.True(next.Success);
            Assert.NotEqual(first.LockValue, next.LockValue);
            Assert.False(await _locker.SafedUnLockAsync(key, first.LockValue));
            Assert.False((await _locker.LockAsync(key)).Success);
        }
        finally
        {
            if (next.Success)
            {
                await _locker.SafedUnLockAsync(key, next.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Auto_renewal_keeps_the_lock_beyond_its_original_expiry(bool useAsync)
    {
        var key = NewKey();
        var owner = useAsync ? await _locker.LockAsync(key, 2, true) : _locker.Lock(key, 2, true);
        var contender = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(owner.Success);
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
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Wrong_token_must_not_stop_the_owners_auto_renewal(bool useAsync)
    {
        var key = NewKey();
        var owner = await _locker.LockAsync(key, 2, true);
        var contender = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(owner.Success);
            var unlocked = useAsync
                ? await _locker.SafedUnLockAsync(key, "not-the-owner")
                : _locker.SafedUnLock(key, "not-the-owner");
            Assert.False(unlocked);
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
            if (owner.Success)
            {
                await _locker.SafedUnLockAsync(key, owner.LockValue);
            }
        }
    }

    [Fact]
    public async Task Distinct_keys_do_not_share_a_lock_when_punctuation_differs()
    {
        var prefix = NewKey();
        var firstKey = $"{prefix}:a:b";
        var secondKey = $"{prefix}:a-b";
        var first = await _locker.LockAsync(firstKey);
        var second = (Success: false, LockValue: string.Empty);
        try
        {
            Assert.True(first.Success);
            second = await _locker.LockAsync(secondKey);
            Assert.True(second.Success);
        }
        finally
        {
            if (second.Success)
            {
                await _locker.SafedUnLockAsync(secondKey, second.LockValue);
            }
            if (first.Success)
            {
                await _locker.SafedUnLockAsync(firstKey, first.LockValue);
            }
        }
    }

    [Fact]
    public async Task Invalid_lock_arguments_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => _locker.Lock(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => _locker.Lock(NewKey(), 0));
        Assert.Throws<ArgumentException>(() => _locker.SafedUnLock(NewKey(), " "));
        await Assert.ThrowsAsync<ArgumentException>(() => _locker.LockAsync(" "));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _locker.LockAsync(NewKey(), -1));
        await Assert.ThrowsAsync<ArgumentException>(() => _locker.SafedUnLockAsync(NewKey(), " "));
    }
}
