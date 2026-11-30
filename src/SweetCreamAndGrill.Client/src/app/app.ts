import { Component,afterNextRender,inject } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { LoadingStore } from './core/services/feedback';
import { AuthService } from './core/services/auth';
import { RouterOutlet } from '@angular/router';

@Component({
  imports: [RouterOutlet,MatProgressBarModule],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {readonly loading=inject(LoadingStore);private auth=inject(AuthService);constructor(){afterNextRender(()=>{void this.auth.initialize()})}}
