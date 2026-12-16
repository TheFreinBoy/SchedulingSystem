import FullCalendar from '@fullcalendar/react';
import dayGridPlugin from '@fullcalendar/daygrid';
import interactionPlugin from '@fullcalendar/interaction';
import { Paper } from '@mui/material';
import ScheduleEventCard from './ScheduleEventCard';

export default function ScheduleCalendar({
    events,
    isAdmin,
    showPositionName,
    positionColorMap,
    dayMaxEvents,
    onDateClick,
    onEventClick,
    onEventDrop,
    onQuickDelete,
}) {
    return (
        <Paper
            elevation={0}
            sx={{
                p: { xs: 1.5, md: 3 },
                borderRadius: '16px',
                minHeight: '76vh',
                '& .fc': {
                    height: dayMaxEvents === false ? 'auto !important' : '72vh',
                },
            }}
        >
            <FullCalendar
                firstDay={1}
                plugins={[dayGridPlugin, interactionPlugin]}
                initialView="dayGridMonth"
                headerToolbar={{
                    left: 'prev,next today',
                    center: 'title',
                    right: 'dayGridMonth,dayGridWeek',
                }}
                buttonText={{ today: 'Сьогодні', month: 'Місяць', week: 'Тиждень' }}
                events={events}
                locale="uk"
                height={dayMaxEvents === false ? 'auto' : '72vh'}
                eventContent={(eventInfo) => (
                    <ScheduleEventCard
                        event={eventInfo.event}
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
