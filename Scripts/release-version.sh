# Tripous.Seven uses 7.YY.MMDD.N with no leading zero on the combined month and day.
valid_release_version() {
    local version=$1 year month_day sequence
    [[ $version =~ ^7\.([0-9]{2})\.([1-9][0-9]{2,3})\.([1-9][0-9]{0,4})$ ]] || return 1
    year=20${BASH_REMATCH[1]}
    month_day=${BASH_REMATCH[2]}
    sequence=${BASH_REMATCH[3]}
    (( sequence <= 65534 )) || return 1
    date -u -d "$year-$((month_day / 100))-$((month_day % 100))" +%F >/dev/null 2>&1
}
