#!/bin/sh
set -eu

if [ "$(id -u)" -ne 0 ]; then
    exec "$@"
fi

media_root="$(realpath -m -- "$LECTORY_MEDIA_ROOT")"
if [ "$media_root" = "/" ]; then
    printf '%s\n' 'LECTORY_MEDIA_ROOT must be a dedicated directory.' >&2
    exit 1
fi

mkdir -p -- "$media_root"
mount_options="$(findmnt --noheadings --output VFS-OPTIONS --target "$media_root")"
case ",$mount_options," in
    *,ro,*) exec gosu app "$@" ;;
esac

if ! gosu app test -r "$media_root" || ! gosu app test -w "$media_root" || ! gosu app test -x "$media_root"; then
    chown --no-dereference -- "$(id -u app):$(id -g app)" "$media_root"
    chmod u+rwx -- "$media_root"
fi

exec gosu app "$@"
