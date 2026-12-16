import { useRef } from 'react';
import FullCalendar from '@fullcalendar/react';
import dayGridPlugin from '@fullcalendar/daygrid';
import interactionPlugin from '@fullcalendar/interaction';
import { Paper, useMediaQuery } from '@mui/material';
import ScheduleEventCard from './ScheduleEventCard';

const TURN_DISTANCE_PX = 40;

/** Сітка приїжджає з того боку, у який гортають календар. */
function animateTurn(container, forward) {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    container
        ?.querySelector('.fc-view-harness')
        ?.animate(
            [{ opacity: 0, transform: `translateX(${forward ? TURN_DISTANCE_PX : -TURN_DISTANCE_PX}px)` }, {}],
            { duration: 360, easing: 'cubic-bezier(.2, .8, .2, 1)' }
        );
}

export default function ScheduleCalendar({
    events,
    freshIds,
    isWorking,
    isAdmin,
    showPositionName,
    positionColorMap,
    dayMaxEvents,
    onDateClick,
    onEventClick,
    onEventDrop,
    onQuickDelete,
}) {
    const isPhone = useMediaQuery((theme) => theme.breakpoints.down('sm'), { noSsr: true });
    const containerRef = useRef(null);
    const shownStartRef = useRef(null);

    const handleDatesSet = ({ start }) => {
        const previous = shownStartRef.current;
        shownStartRef.current = start;
        if (previous && previous.getTime() !== start.getTime()) {
            animateTurn(containerRef.current, start > previous);
        }
    };

    return (
        <Paper
            ref={containerRef}
            elevation={0}
            className={isWorking ? 'calendar-working' : undefined}
            aria-busy={isWorking}
            sx={{ p: { xs: 1.5, md: 2.5 } }}
        >
            <FullCalendar
                firstDay={1}
                plugins={[dayGridPlugin, interactionPlugin]}
                initialView={isPhone ? 'dayGridThreeDays' : 'dayGridMonth'}
                views={{ dayGridThreeDays: { type: 'dayGrid', duration: { days: 3 }, buttonText: '3 дні' } }}
                headerToolbar={{
                    left: 'title',
                    right: `${isPhone ? 'dayGridThreeDays' : 'dayGridWeek'},dayGridMonth today prev,next`,
                }}
                buttonText={{ today: 'Сьогодні', month: 'Місяць', week: 'Тиждень' }}
                buttonHints={{ prev: 'Назад', next: 'Вперед' }}
                events={events}
                datesSet={handleDatesSet}
                locale="uk"
                height="auto"
                eventContent={(eventInfo) => (
                    <ScheduleEventCard
                        event={eventInfo.event}
                        isFresh={freshIds.has(eventInfo.event.id)}
                        isAdmin={isAdmin}
                        showPositionName={showPositionName}
                        positionColorMap={positionColorMap}
                        onQuickDelete={onQuickDelete}
                    />
                )}
                dateClick={isAdmin ? onDateClick : undefined}
                eventClick={isAdmin ? onEventClick : undefined}
                editable={isAdmin}
                eventDurationEditable={false}
                eventDrop={isAdmin ? onEventDrop : undefined}
                dayMaxEvents={dayMaxEvents}
                moreLinkText={(count) => `ще ${count}`}
                eventOrder="-isOwn,title"
            />
        </Paper>
    );
}
