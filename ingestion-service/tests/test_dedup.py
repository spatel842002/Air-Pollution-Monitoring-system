from ingestion_service.dedup import SeenMessageCache


def test_first_message_is_not_seen_before() -> None:
    cache = SeenMessageCache()
    assert cache.seen_before("device-a", 1) is False


def test_repeated_message_is_seen_before() -> None:
    cache = SeenMessageCache()
    cache.seen_before("device-a", 1)
    assert cache.seen_before("device-a", 1) is True


def test_different_devices_do_not_collide() -> None:
    cache = SeenMessageCache()
    cache.seen_before("device-a", 1)
    assert cache.seen_before("device-b", 1) is False


def test_different_sequences_do_not_collide() -> None:
    cache = SeenMessageCache()
    cache.seen_before("device-a", 1)
    assert cache.seen_before("device-a", 2) is False


def test_cache_evicts_oldest_entry_once_full() -> None:
    cache = SeenMessageCache(max_size=2)
    cache.seen_before("device-a", 1)
    cache.seen_before("device-a", 2)
    cache.seen_before("device-a", 3)  # evicts (device-a, 1)
    assert cache.seen_before("device-a", 1) is False
