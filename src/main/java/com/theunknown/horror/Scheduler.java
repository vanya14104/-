package com.theunknown.horror;

import com.theunknown.TheUnknown;

import java.util.ArrayList;
import java.util.List;

/** Простой планировщик отложенных действий на серверных тиках. */
public final class Scheduler {
    private record Task(long at, Runnable action, boolean runOnStop) {}

    private static final List<Task> TASKS = new ArrayList<>();
    private static long tick;

    private Scheduler() {}

    public static void schedule(int delayTicks, Runnable action) {
        schedule(delayTicks, action, false);
    }

    /** runOnStop = выполнить при остановке сервера (например, вернуть изменённые блоки). */
    public static void schedule(int delayTicks, Runnable action, boolean runOnStop) {
        TASKS.add(new Task(tick + Math.max(1, delayTicks), action, runOnStop));
    }

    public static void tick() {
        tick++;
        if (TASKS.isEmpty()) return;
        List<Task> due = new ArrayList<>();
        TASKS.removeIf(t -> {
            if (t.at() <= tick) {
                due.add(t);
                return true;
            }
            return false;
        });
        for (Task t : due) run(t);
    }

    public static void stop() {
        List<Task> pending = new ArrayList<>(TASKS);
        TASKS.clear();
        for (Task t : pending) if (t.runOnStop()) run(t);
    }

    private static void run(Task t) {
        try {
            t.action().run();
        } catch (Exception e) {
            TheUnknown.LOGGER.error("The Unknown: scheduled task failed", e);
        }
    }
}
