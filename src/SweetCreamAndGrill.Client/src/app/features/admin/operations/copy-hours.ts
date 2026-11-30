import {Component,inject} from '@angular/core';
import {MAT_DIALOG_DATA,MatDialogModule,MatDialogRef} from '@angular/material/dialog';
import {FormControl,FormRecord,ReactiveFormsModule} from '@angular/forms';
import {dayNames,weekdays} from './week-draft';

@Component({imports:[MatDialogModule,ReactiveFormsModule],template:`
<h2 mat-dialog-title>Copy {{names[source]}}’s schedule</h2>
<mat-dialog-content><p>Replace the draft periods on the selected days. Nothing is published until you save the weekly schedule.</p>
<fieldset [formGroup]="form"><legend>Target weekdays</legend>@for(day of targets;track day){<label><input type="checkbox" [formControlName]="day.toString()"> {{names[day]}}</label>}</fieldset></mat-dialog-content>
<mat-dialog-actions><button mat-dialog-close>Cancel</button><button class="btn" [disabled]="!selection.length" (click)="ref.close(selection)">Copy to draft</button></mat-dialog-actions>`,styles:[`fieldset{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;border:0;padding:0}fieldset label{display:flex;align-items:center;gap:8px;margin:0}legend{font-weight:600;margin-bottom:12px}`]})
export class CopyHoursDialog {
  readonly source=inject<number>(MAT_DIALOG_DATA); readonly ref=inject(MatDialogRef<CopyHoursDialog,number[]>);
  readonly names=dayNames; readonly targets=weekdays.filter(d=>d!==this.source);
  readonly form=new FormRecord(Object.fromEntries(this.targets.map(d=>[d,new FormControl(false,{nonNullable:true})])));
  get selection(){return this.targets.filter(d=>this.form.controls[d].value);}
}
