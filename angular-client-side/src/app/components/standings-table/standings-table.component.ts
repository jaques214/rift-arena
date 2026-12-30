import { Component, computed, input } from '@angular/core';
import type { Match, Standing } from '@models/match';

@Component({
  selector: 'app-standings-table',
  templateUrl: './standings-table.component.html',
  styleUrls: ['./standings-table.component.css'],
})
export class StandingsTableComponent {
  standings = input.required<Standing[]>();
  matches = input.required<Match[]>();

  private names = computed(
    () => new Map(this.matches().flatMap((m) => [m.teamA, m.teamB].map((t) => [t.tag, t.name]))),
  );

  rows = computed(() => this.standings().map((s) => ({ ...s, name: this.names().get(s.tag) })));
}
