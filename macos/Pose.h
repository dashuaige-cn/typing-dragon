#ifndef TYPING_DRAGON_POSE_H
#define TYPING_DRAGON_POSE_H

#include <string.h>

enum PetMood { PetIdle, PetTyping, PetFast };

typedef struct {
    double keys[11];
    int count;
    double startedAt;
    double lastKeyAt;
    double fastUntil;
    double mouseAt;
    int litKey;
} PetPose;

static inline enum PetMood PetMoodAt(const PetPose *pose, double now)
{
    if (now < pose->fastUntil)
        return PetFast;
    return now - pose->lastKeyAt < 1.22 ? PetTyping : PetIdle;
}

static inline void PetKeyDown(PetPose *pose, double now, int litKey)
{
    if (PetMoodAt(pose, now) == PetIdle)
        pose->startedAt = now;
    pose->lastKeyAt = now;
    pose->litKey = litKey;

    int first = 0;
    while (first < pose->count && now - pose->keys[first] > 1)
        ++first;
    if (!first && pose->count == 11)
        first = 1;
    pose->count -= first;
    memmove(pose->keys, pose->keys + first, pose->count * sizeof(double));
    pose->keys[pose->count++] = now;
    if (pose->count == 11)
        pose->fastUntil = now + 1.3;
}

#endif
